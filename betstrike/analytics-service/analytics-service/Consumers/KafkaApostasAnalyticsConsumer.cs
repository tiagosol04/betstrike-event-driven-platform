using System.Text.Json;
using analytics_service.Events;
using analytics_service.Metrics;
using Confluent.Kafka;

namespace analytics_service.Consumers;

public sealed class KafkaApostasAnalyticsConsumer : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<KafkaApostasAnalyticsConsumer> _logger;

    public KafkaApostasAnalyticsConsumer(
        IConfiguration configuration,
        ILogger<KafkaApostasAnalyticsConsumer> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Task.Run(() => Consume(stoppingToken), stoppingToken);
    }

    private void Consume(CancellationToken stoppingToken)
    {
        var bootstrapServers = _configuration["Kafka:BootstrapServers"] 
            ?? "kafka:9092";
        var topic = _configuration["Kafka:Topics:Apostas"]
            ?? "betstrike.apostas.events";
        var groupId = _configuration["Kafka:ConsumerGroups:ApostasAnalytics"]
            ?? "analytics-service-apostas";

        var config = new ConsumerConfig
        {
            BootstrapServers = bootstrapServers,
            GroupId = groupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();

        consumer.Subscribe(topic);

        _logger.LogInformation(
            "Analytics Kafka consumer de apostas ativo. Topic={Topic}, GroupId={GroupId}",
            topic,
            groupId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = consumer.Consume(stoppingToken);

                if (string.IsNullOrWhiteSpace(result.Message.Value))
                {
                    continue;
                }

                var evento = JsonSerializer.Deserialize<ApostaCriadaEvent>(
                    result.Message.Value,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (evento is null || evento.TipoEvento != "aposta.criada")
                {
                    continue;
                }

                ProcessarApostaCriada(evento);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao consumir evento Kafka de apostas.");
            }
        }

        consumer.Close();
    }

    private void ProcessarApostaCriada(ApostaCriadaEvent evento)
    {
        var competicao = string.IsNullOrWhiteSpace(evento.Competicao)
            ? "desconhecida"
            : evento.Competicao;

        AnalyticsMetrics.ApostasCriadasTotal
            .WithLabels(competicao, evento.TipoAposta)
            .Inc();

        AnalyticsMetrics.VolumeApostadoTotal
            .WithLabels(competicao, evento.CodigoJogo)
            .Inc((double)evento.ValorApostado);

        AnalyticsMetrics.PremioPotencialTotal
            .WithLabels(competicao, evento.CodigoJogo)
            .Inc((double)evento.PremioPotencial);

        _logger.LogInformation(
            "Analytics processou aposta.criada. ApostaId={ApostaId}, CodigoJogo={CodigoJogo}, Tipo={TipoAposta}, Valor={Valor}, Odd={Odd}",
            evento.ApostaId,
            evento.CodigoJogo,
            evento.TipoAposta,
            evento.ValorApostado,
            evento.Odd);
    }
}