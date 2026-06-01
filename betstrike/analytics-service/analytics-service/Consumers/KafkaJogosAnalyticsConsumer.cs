using analytics_service.Messages;
using analytics_service.Metrics;
using Confluent.Kafka;
using System.Text.Json;

namespace analytics_service.Consumers
{
    public sealed class KafkaJogosAnalyticsConsumer : BackgroundService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly IConfiguration _configuration;
        private readonly ILogger<KafkaJogosAnalyticsConsumer> _logger;

        private readonly string _bootstrapServers;
        private readonly string _topic;
        private readonly string _groupId;

        public KafkaJogosAnalyticsConsumer(
            IConfiguration configuration,
            ILogger<KafkaJogosAnalyticsConsumer> logger)
        {
            _configuration = configuration;
            _logger = logger;

            _bootstrapServers = _configuration["Kafka:BootstrapServers"] ?? "localhost:29092";
            _topic = _configuration["Kafka:Topics:Jogos"] ?? "betstrike.jogos.live";
            _groupId = _configuration["Kafka:ConsumerGroups:JogosAnalytics"] ?? "analytics-service-jogos";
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
                "Analytics Kafka consumer ativo. Topic={Topic}, GroupId={GroupId}",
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
                    _logger.LogInformation("Analytics Kafka consumer a terminar.");
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Erro ao consumir evento Kafka no analytics-service.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao processar evento Kafka no analytics-service.");
                }
            }

            consumer.Close();
        }

        private void ProcessMessage(string json)
        {
            var mensagem = JsonSerializer.Deserialize<JogoEventMessage>(json, JsonOptions);

            if (mensagem is null)
            {
                _logger.LogWarning("Evento Kafka inválido recebido no analytics-service: {Json}", json);
                return;
            }

            var tipoEvento = string.IsNullOrWhiteSpace(mensagem.TipoEvento)
                ? "desconhecido"
                : mensagem.TipoEvento.Trim().ToLowerInvariant();

            AnalyticsMetrics.KafkaEventsTotal
                .WithLabels(tipoEvento)
                .Inc();

            AtualizarMetricasPorTipo(tipoEvento, mensagem);
            AtualizarMetricasDeEstado(mensagem);
            AtualizarLatencia(tipoEvento, mensagem);

            _logger.LogInformation(
                "Analytics processou evento Kafka. TipoEvento={TipoEvento}, CodigoJogo={CodigoJogo}, Estado={Estado}, Resultado={GolosCasa}-{GolosFora}",
                tipoEvento,
                mensagem.CodigoJogo,
                mensagem.Estado,
                mensagem.GolosCasa,
                mensagem.GolosFora);
        }

        private static void AtualizarMetricasPorTipo(
            string tipoEvento,
            JogoEventMessage mensagem)
        {
            switch (tipoEvento)
            {
                case "jogo.criado":
                    AnalyticsMetrics.JogosCriadosTotal.Inc();
                    break;

                case "jogo.atualizado":
                    AnalyticsMetrics.JogosAtualizadosTotal.Inc();
                    break;

                case "jogo.finalizado":
                    AnalyticsMetrics.JogosFinalizadosTotal.Inc();

                    var totalGolos = mensagem.GolosCasa + mensagem.GolosFora;

                    if (totalGolos > 0)
                    {
                        var competicao = string.IsNullOrWhiteSpace(mensagem.Competicao)
                            ? "desconhecida"
                            : mensagem.Competicao;

                        AnalyticsMetrics.GolosTotal
                            .WithLabels(competicao)
                            .Inc(totalGolos);
                    }

                    break;
            }
        }

        private static void AtualizarMetricasDeEstado(JogoEventMessage mensagem)
        {
            if (string.IsNullOrWhiteSpace(mensagem.CodigoJogo))
            {
                return;
            }

            var competicao = string.IsNullOrWhiteSpace(mensagem.Competicao)
                ? "desconhecida"
                : mensagem.Competicao;

            AnalyticsMetrics.UltimoEstadoJogo
                .WithLabels(mensagem.CodigoJogo, competicao)
                .Set(mensagem.Estado);
        }

        private static void AtualizarLatencia(
            string tipoEvento,
            JogoEventMessage mensagem)
        {
            if (mensagem.Timestamp == default)
            {
                return;
            }

            var latency = DateTime.UtcNow - mensagem.Timestamp;

            if (latency.TotalSeconds >= 0)
            {
                AnalyticsMetrics.EventProcessingLatencySeconds
                    .WithLabels(tipoEvento)
                    .Observe(latency.TotalSeconds);
            }
        }
    }
}
