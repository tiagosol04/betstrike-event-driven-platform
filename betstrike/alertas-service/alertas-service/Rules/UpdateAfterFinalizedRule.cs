using alertas_service.Messages;
using alertas_service.Models;

namespace alertas_service.Rules
{
    public sealed class UpdateAfterFinalizedRule : IAlertRule
    {
        public string RuleId => "JOGOS_UPDATE_APOS_FINALIZADO";

        public IEnumerable<AlertRuleResult> Evaluate(
            JogoEventMessage message,
            AlertEvaluationContext context)
        {
            var tipoEvento = message.TipoEvento?.Trim().ToLowerInvariant();

            if (tipoEvento != "jogo.atualizado")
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
                Tipo = "AtualizacaoAposFinalizado",
                Severidade = AlertSeverity.Alta,
                CodigoJogo = message.CodigoJogo,
                Competicao = message.Competicao,
                Mensagem = $"Jogo {message.CodigoJogo} recebeu atualização após já estar finalizado.",
                Fingerprint = $"{RuleId}:{message.CodigoJogo}"
            };
        }
    }
}
