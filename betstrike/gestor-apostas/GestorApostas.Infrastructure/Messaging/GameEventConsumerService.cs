using System.Text;
using System.Text.Json;
using GestorApostas.Application.Services;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace GestorApostas.Infrastructure.Messaging
{
    /// <summary>
    /// BackgroundService que escuta a queue RabbitMQ por eventos de jogos
    /// publicados pela Plataforma de Resultados.
    /// 
    /// Fluxo:
    ///   Plataforma de Resultados → publica em exchange "betstrike.jogos"
    ///   Este consumer → consome da queue "gestor-apostas.jogos"
    ///   Processa cada evento chamando o JogoService
    /// 
    /// Exchange: betstrike.jogos (tipo fanout ou topic)
    /// Queue: gestor-apostas.jogos (bound ao exchange)
    /// </summary>
    public class GameEventConsumerService : BackgroundService
    {
        private readonly IRabbitMqConnection _rabbitConnection;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<GameEventConsumerService> _logger;

        // Nomes configuráveis
        private const string ExchangeName = "betstrike.jogos";
        private const string QueueName = "gestor-apostas.jogos";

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

            // Esperar um pouco para o RabbitMQ estar pronto (útil com Docker Compose)
            await Task.Delay(3000, stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ConsumeAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro no consumer. A tentar reconectar em 5 segundos...");
                    await Task.Delay(5000, stoppingToken);
                }
            }
        }

        private async Task ConsumeAsync(CancellationToken stoppingToken)
        {
            var channel = await _rabbitConnection.CreateChannelAsync();

            // Declarar exchange (idempotente — se já existe, não faz nada)
            await channel.ExchangeDeclareAsync(
                exchange: ExchangeName,
                type: ExchangeType.Fanout,
                durable: true,
                autoDelete: false);

            // Declarar queue
            await channel.QueueDeclareAsync(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false);

            // Bind queue ao exchange
            await channel.QueueBindAsync(
                queue: QueueName,
                exchange: ExchangeName,
                routingKey: "");

            // Prefetch: processar 1 mensagem de cada vez
            await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (sender, ea) =>
            {
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);

                _logger.LogInformation("Mensagem recebida: {Json}", json);

                try
                {
                    var mensagem = JsonSerializer.Deserialize<JogoEventMessage>(json,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    if (mensagem != null)
                    {
                        await ProcessarEventoAsync(mensagem);
                    }

                    // ACK — mensagem processada com sucesso
                    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao processar mensagem: {Json}", json);
                    // NACK — requeue para tentar de novo (ou false para descartar)
                    await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                }
            };

            await channel.BasicConsumeAsync(
                queue: QueueName,
                autoAck: false,
                consumer: consumer);

            _logger.LogInformation("A consumir da queue '{Queue}'...", QueueName);

            // Manter o consumer vivo até cancellation
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }

            await channel.CloseAsync();
        }

        /// <summary>
        /// Processa um evento de jogo chamando o JogoService adequado.
        /// Usa um scope de DI porque os services são Scoped.
        /// </summary>
        private async Task ProcessarEventoAsync(JogoEventMessage msg)
        {
            // Criar scope para resolver services Scoped
            using var scope = _scopeFactory.CreateScope();
            var jogoService = scope.ServiceProvider.GetRequiredService<IJogoService>();

            switch (msg.TipoEvento?.ToLower())
            {
                case "jogo.criado":
                    _logger.LogInformation("Novo jogo: {Codigo} — {Casa} vs {Fora}",
                        msg.CodigoJogo, msg.EquipaCasa, msg.EquipaFora);

                    var novoJogo = new Jogo
                    {
                        CodigoJogo = msg.CodigoJogo,
                        DataHora = msg.DataHora,
                        EquipaCasa = msg.EquipaCasa,
                        EquipaFora = msg.EquipaFora,
                        Competicao = msg.Competicao,
                        Estado = EstadoJogo.Agendado
                    };
                    await jogoService.InserirJogoAsync(novoJogo);
                    break;

                case "jogo.atualizado":
                    _logger.LogInformation("Jogo atualizado: {Codigo} → Estado={Estado}, Golos={Casa}-{Fora}",
                        msg.CodigoJogo, msg.Estado, msg.GolosCasa, msg.GolosFora);

                    await jogoService.AtualizarEstadoResultadoAsync(
                        msg.CodigoJogo,
                        (EstadoJogo)msg.Estado,
                        msg.GolosCasa,
                        msg.GolosFora);
                    break;

                case "jogo.finalizado":
                    _logger.LogInformation("Jogo finalizado: {Codigo} — Resultado: {Casa}-{Fora}",
                        msg.CodigoJogo, msg.GolosCasa, msg.GolosFora);

                    // Atualizar para Finalizado (o service resolve as apostas automaticamente)
                    await jogoService.AtualizarEstadoResultadoAsync(
                        msg.CodigoJogo,
                        EstadoJogo.Finalizado,
                        msg.GolosCasa,
                        msg.GolosFora);
                    break;

                default:
                    _logger.LogWarning("Tipo de evento desconhecido: '{Tipo}'", msg.TipoEvento);
                    break;
            }
        }
    }
}
