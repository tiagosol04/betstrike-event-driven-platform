using alertas_service.Messages;
using alertas_service.Models;

namespace alertas_service.Rules
{
    public sealed class LargeGoalDifferenceRule : IAlertRule
    {
        private readonly int _largeDifferenceThreshold;
        private readonly int _criticalDifferenceThreshold;

        public LargeGoalDifferenceRule(IConfiguration configuration)
        {
            _largeDifferenceThreshold = configuration.GetValue<int>(
                "AlertRules:Goals:LargeDifferenceThreshold",
                4);

            _criticalDifferenceThreshold = configuration.GetValue<int>(
                "AlertRules:Goals:CriticalDifferenceThreshold",
                5);
        }

        public string RuleId => "JOGOS_DIFERENCA_GOLOS_ELEVADA";

        public IEnumerable<AlertRuleResult> Evaluate(
            JogoEventMessage message,
            AlertEvaluationContext context)
        {
            var tipoEvento = message.TipoEvento?.Trim().ToLowerInvariant();

            if (tipoEvento != "jogo.finalizado")
            {
                yield break;
            }

            var diferenca = Math.Abs(message.GolosCasa - message.GolosFora);

            if (diferenca < _largeDifferenceThreshold)
            {
                yield break;
            }

            yield return new AlertRuleResult
            {
                RuleId = RuleId,
                Tipo = "DiferencaGolosElevada",
                Severidade = diferenca >= _criticalDifferenceThreshold
                    ? AlertSeverity.Alta
                    : AlertSeverity.Media,
                CodigoJogo = message.CodigoJogo,
                Competicao = message.Competicao,
                Mensagem = $"Jogo {message.CodigoJogo} finalizado com diferença de {diferenca} golos.",
                Fingerprint = $"{RuleId}:{message.CodigoJogo}"
            };
        }
    }
}
