using alertas_service.Messages;
using alertas_service.Models;

namespace alertas_service.Rules
{
    public sealed class HighKafkaLatencyRule : IAlertRule
    {
        private readonly double _latenciaMediaSegundos;
        private readonly double _latenciaAltaSegundos;
        private readonly double _ignorarEventosComMaisDeSegundos;

        public HighKafkaLatencyRule(IConfiguration configuration)
        {
            _latenciaMediaSegundos = configuration.GetValue<double>(
                "AlertRules:Latency:MediaSeconds",
                30);

            _latenciaAltaSegundos = configuration.GetValue<double>(
                "AlertRules:Latency:AltaSeconds",
                120);

            _ignorarEventosComMaisDeSegundos = configuration.GetValue<double>(
                "AlertRules:Latency:IgnoreEventsOlderThanSeconds",
                900);
        }

        public string RuleId => "JOGOS_LATENCIA_KAFKA_ALTA";

        public IEnumerable<AlertRuleResult> Evaluate(
            JogoEventMessage message,
            AlertEvaluationContext context)
        {
            if (message.Timestamp == default)
            {
                yield break;
            }

            var idadeEvento = context.NowUtc - message.Timestamp;

            if (idadeEvento.TotalSeconds < 0)
            {
                yield break;
            }

            // Evita falsos positivos quando o serviço faz replay de eventos antigos do Kafka.
            if (idadeEvento.TotalSeconds > _ignorarEventosComMaisDeSegundos)
            {
                yield break;
            }

            if (idadeEvento.TotalSeconds <= _latenciaMediaSegundos)
            {
                yield break;
            }

            yield return new AlertRuleResult
            {
                RuleId = RuleId,
                Tipo = "LatenciaKafkaAlta",
                Severidade = idadeEvento.TotalSeconds > _latenciaAltaSegundos
                    ? AlertSeverity.Alta
                    : AlertSeverity.Media,
                CodigoJogo = message.CodigoJogo,
                Competicao = message.Competicao,
                Mensagem = $"Evento {message.TipoEvento} do jogo {message.CodigoJogo} chegou com latência de {idadeEvento.TotalSeconds:F1}s.",
                Fingerprint = $"{RuleId}:{message.CodigoJogo}:{message.TipoEvento}"
            };
        }
    }
}
