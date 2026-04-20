using System.Text;
using System.Text.Json;
using GestorApostas.Application.Services.JogoService;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Events;
using GestorApostas.Infrastructure.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace GestorApostas.Infrastructure.Messaging
{
    /// <summary>
    /// BackgroundService que consome eventos de jogos publicados no RabbitMQ
    /// pela Plataforma de Resultados.
    ///
    /// Fluxo:
    ///   Plataforma de Resultados → exchange "betstrike.jogos"
    ///   Gestor de Apostas → queue "gestor-apostas.jogos"
    /// </summary>
    public class GameEventConsumerService : BackgroundService
    {
        private const string ExchangeName = "betstrike.jogos";
        private const string QueueName = "gestor-apostas.jogos";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly IRabbitMqConnection _rabbitConnection;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<GameEventConsumerService> _logger;

        public GameEventConsumerService(
            IRabbitMqConnection rabbitConnection,
            IServiceScopeFactory scopeFactory,
            ILogger<GameEventConsumerService> logger)
        {
            _rabbitConnection = rabbitConnection;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("GameEventConsumer a iniciar...");

            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ConsumeAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    _logger.LogInformation("GameEventConsumer a terminar por cancelamento.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro no consumer. Nova tentativa dentro de 5 segundos...");
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
            }
        }

        private async Task ConsumeAsync(CancellationToken stoppingToken)
        {
            await using var channel = await _rabbitConnection.CreateChannelAsync();

            await DeclareInfrastructureAsync(channel);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (_, ea) => await OnMessageReceivedAsync(channel, ea);

            await channel.BasicConsumeAsync(
                queue: QueueName,
                autoAck: false,
                consumer: consumer);

            _logger.LogInformation("Consumer ativo na queue '{QueueName}'.", QueueName);

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }

            await channel.CloseAsync();
        }

        private static async Task DeclareInfrastructureAsync(IChannel channel)
        {
            await channel.ExchangeDeclareAsync(
                exchange: ExchangeName,
                type: ExchangeType.Fanout,
                durable: true,
                autoDelete: false);

            await channel.QueueDeclareAsync(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false);

            await channel.QueueBindAsync(
                queue: QueueName,
                exchange: ExchangeName,
                routingKey: string.Empty);

            await channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: 1,
                global: false);
        }

        private async Task OnMessageReceivedAsync(IChannel channel, BasicDeliverEventArgs ea)
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());

            _logger.LogInformation("Mensagem recebida da queue '{QueueName}': {Json}", QueueName, json);

            try
            {
                var mensagem = JsonSerializer.Deserialize<JogoEventMessage>(json, JsonOptions);

                if (mensagem is null)
                {
                    _logger.LogWarning("Mensagem recebida mas não foi possível desserializar para JogoEventMessage.");

                    BetStrikeMetrics.MensagensErro.Inc();

                    await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                    return;
                }

                await ProcessarEventoAsync(mensagem);

                BetStrikeMetrics.MensagensRecebidas
                    .WithLabels(mensagem.TipoEvento ?? "desconhecido")
                    .Inc();

                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar mensagem: {Json}", json);

                BetStrikeMetrics.MensagensErro.Inc();

                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
            }
        }

        private async Task ProcessarEventoAsync(JogoEventMessage mensagem)
        {
            using var scope = _scopeFactory.CreateScope();
            var jogoService = scope.ServiceProvider.GetRequiredService<IJogoService>();

            var tipoEvento = mensagem.TipoEvento?.Trim().ToLowerInvariant();

            switch (tipoEvento)
            {
                case "jogo.criado":
                    await ProcessarJogoCriadoAsync(jogoService, mensagem);
                    break;

                case "jogo.atualizado":
                    await ProcessarJogoAtualizadoAsync(jogoService, mensagem);
                    break;

                case "jogo.finalizado":
                    await ProcessarJogoFinalizadoAsync(jogoService, mensagem);
                    break;

                default:
                    _logger.LogWarning("Tipo de evento desconhecido: '{TipoEvento}'", mensagem.TipoEvento);
                    break;
            }
        }

        private async Task ProcessarJogoCriadoAsync(IJogoService jogoService, JogoEventMessage mensagem)
        {
            _logger.LogInformation(
                "Novo jogo recebido: {CodigoJogo} — {EquipaCasa} vs {EquipaFora}",
                mensagem.CodigoJogo,
                mensagem.EquipaCasa,
                mensagem.EquipaFora);

            var novoJogo = new Jogo
            {
                CodigoJogo = mensagem.CodigoJogo,
                DataHora = mensagem.DataHora,
                EquipaCasa = mensagem.EquipaCasa,
                EquipaFora = mensagem.EquipaFora,
                Competicao = mensagem.Competicao,
                Estado = EstadoJogo.Agendado
            };

            await jogoService.InserirJogoAsync(novoJogo);

            BetStrikeMetrics.JogosInseridos.Inc();
        }

        private async Task ProcessarJogoAtualizadoAsync(IJogoService jogoService, JogoEventMessage mensagem)
        {
            if (!Enum.IsDefined(typeof(EstadoJogo), mensagem.Estado))
            {
                _logger.LogWarning(
                    "Estado inválido recebido no evento 'jogo.atualizado' para o jogo {CodigoJogo}: {Estado}",
                    mensagem.CodigoJogo,
                    mensagem.Estado);

                BetStrikeMetrics.MensagensErro.Inc();
                return;
            }

            var estadoJogo = (EstadoJogo)mensagem.Estado;

            _logger.LogInformation(
                "Atualização de jogo recebida: {CodigoJogo} → Estado={Estado}, Golos={GolosCasa}-{GolosFora}",
                mensagem.CodigoJogo,
                estadoJogo,
                mensagem.GolosCasa,
                mensagem.GolosFora);

            await jogoService.AtualizarEstadoResultadoAsync(
                mensagem.CodigoJogo,
                estadoJogo,
                mensagem.GolosCasa,
                mensagem.GolosFora);

            BetStrikeMetrics.JogosAtualizados
                .WithLabels(estadoJogo.ToString())
                .Inc();
        }

        private async Task ProcessarJogoFinalizadoAsync(IJogoService jogoService, JogoEventMessage mensagem)
        {
            _logger.LogInformation(
                "Jogo finalizado recebido: {CodigoJogo} — Resultado {GolosCasa}-{GolosFora}",
                mensagem.CodigoJogo,
                mensagem.GolosCasa,
                mensagem.GolosFora);

            await jogoService.AtualizarEstadoResultadoAsync(
                mensagem.CodigoJogo,
                EstadoJogo.Finalizado,
                mensagem.GolosCasa,
                mensagem.GolosFora);

            BetStrikeMetrics.JogosAtualizados
                .WithLabels(EstadoJogo.Finalizado.ToString())
                .Inc();

            BetStrikeMetrics.ResultadosInseridos.Inc();
        }
    }
}