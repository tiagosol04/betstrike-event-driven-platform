using Confluent.Kafka;
using GestorApostas.Application.IRepository;
using GestorApostas.Application.Messaging;
using GestorApostas.Application.Services.JogoService;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Events;
using GestorApostas.Infrastructure.Metrics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace GestorApostas.Infrastructure.Messaging;

public sealed class KafkaGameEventConsumerService : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<KafkaGameEventConsumerService> _logger;
    private readonly string _bootstrapServers;
    private readonly string _topic;
    private readonly string _groupId;

    public KafkaGameEventConsumerService(
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory,
        ILogger<KafkaGameEventConsumerService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;

        _bootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:29092";
        _topic = configuration["Kafka:TopicJogos"] ?? "betstrike.jogos.live";
        _groupId = configuration["Kafka:GroupId"] ?? "gestor-apostas";
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Task.Run(() => ConsumeLoop(stoppingToken), stoppingToken);
    }

    private void ConsumeLoop(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _bootstrapServers,
            GroupId = _groupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();

        consumer.Subscribe(_topic);

        _logger.LogInformation(
            "Kafka consumer ativo. Topic={Topic}, GroupId={GroupId}",
            _topic,
            _groupId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = consumer.Consume(stoppingToken);

                if (result?.Message?.Value is null)
                {
                    continue;
                }

                ProcessKafkaMessageAsync(result.Message.Value, stoppingToken)
                    .GetAwaiter()
                    .GetResult();

                consumer.Commit(result);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Kafka consumer a terminar por cancelamento.");
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Erro ao consumir mensagem Kafka.");
                BetStrikeMetrics.MensagensErro.Inc();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar mensagem Kafka.");
                BetStrikeMetrics.MensagensErro.Inc();
            }
        }

        consumer.Close();
    }

    private async Task ProcessKafkaMessageAsync(
        string json,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Evento Kafka recebido: {Json}", json);

        var mensagem = JsonSerializer.Deserialize<JogoEventMessage>(json, JsonOptions);

        if (mensagem is null)
        {
            _logger.LogWarning("Não foi possível desserializar o evento Kafka.");
            BetStrikeMetrics.MensagensErro.Inc();
            return;
        }

        await ProcessarEventoAsync(mensagem);

        BetStrikeMetrics.MensagensRecebidas
            .WithLabels(mensagem.TipoEvento ?? "desconhecido")
            .Inc();
    }

    private async Task ProcessarEventoAsync(JogoEventMessage mensagem)
    {
        using var scope = _scopeFactory.CreateScope();

        var jogoService = scope.ServiceProvider.GetRequiredService<IJogoService>();
        var jobPublisher = scope.ServiceProvider.GetRequiredService<IResolverApostasJobPublisher>();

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
                await ProcessarJogoFinalizadoAsync(jogoService, jobPublisher, mensagem);
                break;

            default:
                _logger.LogWarning(
                    "Tipo de evento desconhecido: {TipoEvento}",
                    mensagem.TipoEvento);
                break;
        }
    }

    private async Task ProcessarJogoCriadoAsync(
        IJogoService jogoService,
        JogoEventMessage mensagem)
    {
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

        _logger.LogInformation(
            "Jogo criado via Kafka: {CodigoJogo}",
            mensagem.CodigoJogo);
    }

    private async Task ProcessarJogoAtualizadoAsync(
        IJogoService jogoService,
        JogoEventMessage mensagem)
    {
        if (!Enum.IsDefined(typeof(EstadoJogo), mensagem.Estado))
        {
            _logger.LogWarning(
                "Estado inválido recebido via Kafka. CodigoJogo={CodigoJogo}, Estado={Estado}",
                mensagem.CodigoJogo,
                mensagem.Estado);

            BetStrikeMetrics.MensagensErro.Inc();
            return;
        }

        var estadoJogo = (EstadoJogo)mensagem.Estado;

        await jogoService.AtualizarEstadoResultadoAsync(
            mensagem.CodigoJogo,
            estadoJogo,
            mensagem.GolosCasa,
            mensagem.GolosFora);

        BetStrikeMetrics.JogosAtualizados
            .WithLabels(estadoJogo.ToString())
            .Inc();

        _logger.LogInformation(
            "Jogo atualizado via Kafka: {CodigoJogo}, Estado={Estado}, Resultado={GolosCasa}-{GolosFora}",
            mensagem.CodigoJogo,
            estadoJogo,
            mensagem.GolosCasa,
            mensagem.GolosFora);
    }

    private async Task ProcessarJogoFinalizadoAsync(
        IJogoService jogoService,
        IResolverApostasJobPublisher jobPublisher,
        JogoEventMessage mensagem)
    {
        await jogoService.AtualizarEstadoResultadoAsync(
            mensagem.CodigoJogo,
            EstadoJogo.Finalizado,
            mensagem.GolosCasa,
            mensagem.GolosFora);

        // Calcular prioridade com base no impacto operacional do jogo
        var prioridade = await CalcularPrioridadeAsync(
            mensagem.CodigoJogo,
            EstadoJogo.Finalizado);

        await jobPublisher.PublishAsync(
            mensagem.CodigoJogo,
            EstadoJogo.Finalizado,
            mensagem.GolosCasa,
            mensagem.GolosFora,
            CancellationToken.None,
            prioridade);

        BetStrikeMetrics.JogosAtualizados
            .WithLabels(EstadoJogo.Finalizado.ToString())
            .Inc();

        BetStrikeMetrics.ResultadosInseridos.Inc();

        _logger.LogInformation(
            "Jogo finalizado via Kafka e job de resolução publicado no RabbitMQ. CodigoJogo={CodigoJogo}, Resultado={GolosCasa}-{GolosFora}, Prioridade={Prioridade}, NivelPrioridade={NivelPrioridade}",
            mensagem.CodigoJogo,
            mensagem.GolosCasa,
            mensagem.GolosFora,
            prioridade,
            PrioridadeJob.NomePrioridade(prioridade));
    }

    private async Task<byte> CalcularPrioridadeAsync(
        string codigoJogo,
        EstadoJogo estadoJogo)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var jogoRepo = scope.ServiceProvider.GetRequiredService<IJogoRepository>();
            var jogo = await jogoRepo.ObterPorCodigoAsync(codigoJogo);

            return PrioridadeJob.Calcular(
                estadoJogo,
                jogo?.NumeroApostasPendentes,
                jogo?.VolumeTotalApostado);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Não foi possível calcular prioridade para {CodigoJogo}. A usar Normal.",
                codigoJogo);
            return PrioridadeJob.Normal;
        }
    }
}