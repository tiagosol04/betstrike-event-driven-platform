using alertas_service.Messages;
using alertas_service.Metrics;
using alertas_service.Services;
using Confluent.Kafka;
using System.Text.Json;

namespace alertas_service.Consumers
{
    public sealed class KafkaJogosAlertasConsumer : BackgroundService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly IConfiguration _configuration;
        private readonly ILogger<KafkaJogosAlertasConsumer> _logger;
        private readonly AlertEngine _alertEngine;

        private readonly string _bootstrapServers;
        private readonly string _topic;
        private readonly string _groupId;

        public KafkaJogosAlertasConsumer(
            IConfiguration configuration,
            ILogger<KafkaJogosAlertasConsumer> logger,
            AlertEngine alertEngine)
        {
            _configuration = configuration;
            _logger = logger;
            _alertEngine = alertEngine;

            _bootstrapServers = _configuration["Kafka:BootstrapServers"] ?? "localhost:29092";
            _topic = _configuration["Kafka:TopicJogos"] ?? "betstrike.jogos.live";
            _groupId = _configuration["Kafka:GroupId"] ?? "alertas-service";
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
                "Alertas Kafka consumer ativo. Topic={Topic}, GroupId={GroupId}",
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

                    ProcessMessage(result.Message.Value);

                    consumer.Commit(result);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    _logger.LogInformation("Alertas Kafka consumer a terminar.");
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Erro ao consumir evento Kafka no alertas-service.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao processar evento Kafka no alertas-service.");
                }
            }

            consumer.Close();
        }

        private void ProcessMessage(string json)
        {
            var message = JsonSerializer.Deserialize<JogoEventMessage>(json, JsonOptions);

            if (message is null || string.IsNullOrWhiteSpace(message.CodigoJogo))
            {
                AlertasMetrics.EventosInvalidosTotal.Inc();

                _logger.LogWarning(
                    "Evento inválido recebido pelo alertas-service: {Json}",
                    json);

                return;
            }

            var tipoEvento = string.IsNullOrWhiteSpace(message.TipoEvento)
                ? "desconhecido"
                : message.TipoEvento.Trim().ToLowerInvariant();

            AlertasMetrics.KafkaEventsTotal
                .WithLabels(tipoEvento)
                .Inc();

            _alertEngine.Evaluate(message);

            _logger.LogInformation(
                "Alertas processou evento Kafka. TipoEvento={TipoEvento}, CodigoJogo={CodigoJogo}, Estado={Estado}, Resultado={GolosCasa}-{GolosFora}",
                tipoEvento,
                message.CodigoJogo,
                message.Estado,
                message.GolosCasa,
                message.GolosFora);
        }
    }
}
