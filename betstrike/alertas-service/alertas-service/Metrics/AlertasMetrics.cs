using Prometheus;

namespace alertas_service.Metrics
{
    public class AlertasMetrics
    {
        public static readonly Counter KafkaEventsTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_alertas_kafka_events_total",
                "Total de eventos Kafka processados pelo alertas-service.",
                new CounterConfiguration
                {
                    LabelNames = new[] { "tipo_evento" }
                });

        public static readonly Counter AlertasGeradosTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_alertas_gerados_total",
                "Total de alertas gerados.",
                new CounterConfiguration
                {
                    LabelNames = new[] { "rule_id", "tipo", "severidade" }
                });

        public static readonly Counter AlertasSuprimidosTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_alertas_suprimidos_total",
                "Total de alertas suprimidos por deduplicação/cooldown.",
                new CounterConfiguration
                {
                    LabelNames = new[] { "rule_id" }
                });

        public static readonly Counter EventosInvalidosTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_alertas_eventos_invalidos_total",
                "Total de eventos inválidos recebidos.");

        public static readonly Gauge AlertasAtivos = Prometheus.Metrics
            .CreateGauge(
                "betstrike_alertas_ativos",
                "Número atual de alertas ativos.");

        public static readonly Counter GrafanaNotificacoesTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_alertas_grafana_notificacoes_total",
                "Total de notificacoes recebidas via webhook do Grafana.");
    }
}
