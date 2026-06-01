using alertas_service.Messages;
using alertas_service.Models;

namespace alertas_service.Rules
{
    public sealed class StateRegressionRule : IAlertRule
    {
        public string RuleId => "JOGOS_REGRESSAO_ESTADO";

        public IEnumerable<AlertRuleResult> Evaluate(
            JogoEventMessage message,
            AlertEvaluationContext context)
        {
            if (string.IsNullOrWhiteSpace(message.CodigoJogo))
            {
                yield break;
            }

            var state = context.GameStateStore.GetOrCreate(message.CodigoJogo);

            if (state.LastEstado.HasValue && message.Estado < state.LastEstado.Value)
            {
                yield return new AlertRuleResult
                {
                    RuleId = RuleId,
                    Tipo = "RegressaoEstadoJogo",
                    Severidade = AlertSeverity.Alta,
                    CodigoJogo = message.CodigoJogo,
                    Competicao = message.Competicao,
                    Mensagem = $"Jogo {message.CodigoJogo} regrediu do estado {state.LastEstado.Value} para {message.Estado}.",
                    Fingerprint = $"{RuleId}:{message.CodigoJogo}:{state.LastEstado.Value}->{message.Estado}"
                };
            }
        }
    }
}
