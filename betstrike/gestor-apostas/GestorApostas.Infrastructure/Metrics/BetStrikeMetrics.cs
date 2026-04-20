using Prometheus;

namespace GestorApostas.Infrastructure.Metrics
{
    /// <summary>
    /// Métricas de negócio custom da plataforma BetStrike.
    /// Expostas em /metrics e consumidas pelo Prometheus / Grafana.
    /// </summary>
    public static class BetStrikeMetrics
    {
        // ==================== APOSTAS ====================

        public static readonly Counter ApostasRegistadas = Prometheus.Metrics.CreateCounter(
            "betstrike_apostas_registadas_total",
            "Total de apostas registadas na plataforma.",
            new CounterConfiguration { LabelNames = new[] { "tipo_aposta" } });

        public static readonly Counter ApostasCanceladas = Prometheus.Metrics.CreateCounter(
            "betstrike_apostas_canceladas_total",
            "Total de apostas canceladas manualmente.");

        public static readonly Counter ApostasValorTotal = Prometheus.Metrics.CreateCounter(
            "betstrike_apostas_valor_apostado_euros_total",
            "Volume total apostado em euros.",
            new CounterConfiguration { LabelNames = new[] { "tipo_aposta" } });

        // ==================== JOGOS ====================

        public static readonly Counter JogosInseridos = Prometheus.Metrics.CreateCounter(
            "betstrike_jogos_inseridos_total",
            "Total de jogos inseridos no sistema.");

        public static readonly Counter JogosAtualizados = Prometheus.Metrics.CreateCounter(
            "betstrike_jogos_atualizados_total",
            "Total de atualizacoes de estado/resultado de jogos.",
            new CounterConfiguration { LabelNames = new[] { "novo_estado" } });

        public static readonly Counter JogosRemovidos = Prometheus.Metrics.CreateCounter(
            "betstrike_jogos_removidos_total",
            "Total de jogos removidos.");

        // ==================== UTILIZADORES ====================

        public static readonly Counter UtilizadoresCriados = Prometheus.Metrics.CreateCounter(
            "betstrike_utilizadores_criados_total",
            "Total de utilizadores registados na plataforma.");

        // ==================== PAGAMENTOS ====================

        public static readonly Counter DepositosRealizados = Prometheus.Metrics.CreateCounter(
            "betstrike_depositos_total",
            "Total de depositos efetuados.");

        public static readonly Counter DepositosValorTotal = Prometheus.Metrics.CreateCounter(
            "betstrike_depositos_valor_euros_total",
            "Volume total depositado em euros.");

        // ==================== RESULTADOS ====================

        public static readonly Counter ResultadosInseridos = Prometheus.Metrics.CreateCounter(
            "betstrike_resultados_inseridos_total",
            "Total de resultados processados.");

        // ==================== RABBITMQ ====================

        public static readonly Counter MensagensRecebidas = Prometheus.Metrics.CreateCounter(
            "betstrike_rabbitmq_mensagens_recebidas_total",
            "Total de mensagens recebidas do RabbitMQ.",
            new CounterConfiguration { LabelNames = new[] { "tipo_evento" } });

        public static readonly Counter MensagensErro = Prometheus.Metrics.CreateCounter(
            "betstrike_rabbitmq_mensagens_erro_total",
            "Total de mensagens com erro de processamento.");

        // ==================== ERROS DE NEGÓCIO ====================

        public static readonly Counter ErrosNegocio = Prometheus.Metrics.CreateCounter(
            "betstrike_erros_negocio_total",
            "Total de erros de regras de negocio.",
            new CounterConfiguration { LabelNames = new[] { "tipo" } });
    }
}