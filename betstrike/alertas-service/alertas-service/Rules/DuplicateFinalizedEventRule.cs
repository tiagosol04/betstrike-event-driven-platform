using alertas_service.Messages;
using alertas_service.Models;

namespace alertas_service.Rules
{
    public sealed class DuplicateFinalizedEventRule : IAlertRule
    {
        public string RuleId => "JOGOS_FINALIZACAO_DUPLICADA";

        public IEnumerable<AlertRuleResult> Evaluate(
            JogoEventMessage message,
            AlertEvaluationContext context)
        {
            var tipoEvento = message.TipoEvento?.Trim().ToLowerInvariant();

            if (tipoEvento != "jogo.finalizado")
            {
                yield break;
            }

            var state = context.GameStateStore.GetOrCreate(message.CodigoJogo);

            if (!state.Finalizado)
            {
                yield break;
            }

            yield return new AlertRuleResult
            {
                RuleId = RuleId,
                Tipo = "FinalizacaoDuplicada",
                Severidade = AlertSeverity.Media,
                CodigoJogo = message.CodigoJogo,
                Competicao = message.Competicao,
                Mensagem = $"Jogo {message.CodigoJogo} recebeu evento de finalização duplicado.",
                Fingerprint = $"{RuleId}:{message.CodigoJogo}"
            };
        }
    }
}
