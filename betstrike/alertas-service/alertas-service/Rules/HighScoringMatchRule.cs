using alertas_service.Messages;
using alertas_service.Models;

namespace alertas_service.Rules
{
    public sealed class HighScoringMatchRule : IAlertRule
    {
        private readonly int _highScoringThreshold;
        private readonly int _criticalScoringThreshold;

        public HighScoringMatchRule(IConfiguration configuration)
        {
            _highScoringThreshold = configuration.GetValue<int>(
                "AlertRules:Goals:HighScoringThreshold",
                6);

            _criticalScoringThreshold = configuration.GetValue<int>(
                "AlertRules:Goals:CriticalScoringThreshold",
                8);
        }

        public string RuleId => "JOGOS_MUITOS_GOLOS";

        public IEnumerable<AlertRuleResult> Evaluate(
            JogoEventMessage message,
            AlertEvaluationContext context)
        {
            var tipoEvento = message.TipoEvento?.Trim().ToLowerInvariant();

            if (tipoEvento != "jogo.finalizado")
            {
                yield break;
            }

            var totalGolos = message.GolosCasa + message.GolosFora;

            if (totalGolos < _highScoringThreshold)
            {
                yield break;
            }

            yield return new AlertRuleResult
            {
                RuleId = RuleId,
                Tipo = "MuitosGolos",
                Severidade = totalGolos >= _criticalScoringThreshold
                    ? AlertSeverity.Alta
                    : AlertSeverity.Media,
                CodigoJogo = message.CodigoJogo,
                Competicao = message.Competicao,
                Mensagem = $"Jogo {message.CodigoJogo} finalizado com {totalGolos} golos.",
                Fingerprint = $"{RuleId}:{message.CodigoJogo}"
            };
        }
    }
}
