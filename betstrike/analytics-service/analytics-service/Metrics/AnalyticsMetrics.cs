using Prometheus;

namespace analytics_service.Metrics
{
    public static class AnalyticsMetrics
    {
        public static readonly Counter KafkaEventsTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_analytics_kafka_events_total",
                "Total de eventos Kafka processados pelo analytics-service.",
                new CounterConfiguration
                {
                    LabelNames = new[] { "tipo_evento" }
                });

        public static readonly Counter JogosCriadosTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_analytics_jogos_criados_total",
                "Total de jogos criados recebidos via Kafka.");

        public static readonly Counter JogosAtualizadosTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_analytics_jogos_atualizados_total",
                "Total de atualizações de jogos recebidas via Kafka.");

        public static readonly Counter JogosFinalizadosTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_analytics_jogos_finalizados_total",
                "Total de jogos finalizados recebidos via Kafka.");

        public static readonly Counter GolosTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_analytics_golos_total",
                "Total acumulado de golos observados em eventos de jogos.",
                new CounterConfiguration
                {
                    LabelNames = new[] { "competicao" }
                });

        public static readonly Gauge UltimoEstadoJogo = Prometheus.Metrics
            .CreateGauge(
                "betstrike_analytics_jogo_estado_atual",
                "Último estado conhecido de cada jogo.",
                new GaugeConfiguration
                {
                    LabelNames = new[] { "codigo_jogo", "competicao" }
                });

        public static readonly Histogram EventProcessingLatencySeconds = Prometheus.Metrics
            .CreateHistogram(
                "betstrike_analytics_event_processing_latency_seconds",
                "Latência entre a criação do evento e o processamento no analytics-service.",
                new HistogramConfiguration
                {
                    Buckets = Histogram.ExponentialBuckets(
                        start: 0.1,
                        factor: 2,
                        count: 10),
                    LabelNames = new[] { "tipo_evento" }
                });

        public static readonly Counter ApostasCriadasTotal = Prometheus.Metrics
    .CreateCounter(
        "betstrike_analytics_apostas_criadas_total",
        "Total de apostas criadas processadas pelo analytics-service.",
        new CounterConfiguration
        {
            LabelNames = new[] { "competicao", "tipo_aposta" }
        });

        public static readonly Counter VolumeApostadoTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_analytics_volume_apostado_total",
                "Volume total apostado processado pelo analytics-service.",
                new CounterConfiguration
                {
                    LabelNames = new[] { "competicao", "codigo_jogo" }
                });

        public static readonly Counter PremioPotencialTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_analytics_premio_potencial_total",
                "Total de prémios potenciais das apostas criadas.",
                new CounterConfiguration
                {
                    LabelNames = new[] { "competicao", "codigo_jogo" }
                });
    }
}
