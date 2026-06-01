using alertas_service.Messages;
using alertas_service.Models;

namespace alertas_service.Rules
{
    public sealed class EventStormRule : IAlertRule
    {
        private readonly int _threshold;
        private readonly int _windowSeconds;

        public EventStormRule(IConfiguration configuration)
        {
            _threshold = configuration.GetValue<int>(
                "AlertRules:EventStorm:Threshold",
                20);

            _windowSeconds = configuration.GetValue<int>(
                "AlertRules:EventStorm:WindowSeconds",
                60);
        }

        public string RuleId => "JOGOS_EVENT_STORM";

        public IEnumerable<AlertRuleResult> Evaluate(
            JogoEventMessage message,
            AlertEvaluationContext context)
        {
            if (string.IsNullOrWhiteSpace(message.CodigoJogo))
            {
                yield break;
            }

            var state = context.GameStateStore.GetOrCreate(message.CodigoJogo);

            var eventTime = message.Timestamp == default
                ? context.NowUtc
                : message.Timestamp;

            state.RecentEventsUtc.Enqueue(eventTime);

            while (state.RecentEventsUtc.Count > 0 &&
                   eventTime - state.RecentEventsUtc.Peek() > TimeSpan.FromSeconds(_windowSeconds))
            {
                state.RecentEventsUtc.Dequeue();
            }

            if (state.RecentEventsUtc.Count < _threshold)
            {
                yield break;
            }

            yield return new AlertRuleResult
            {
                RuleId = RuleId,
                Tipo = "EventStorm",
                Severidade = AlertSeverity.Alta,
                CodigoJogo = message.CodigoJogo,
                Competicao = message.Competicao,
                Mensagem = $"Jogo {message.CodigoJogo} recebeu {state.RecentEventsUtc.Count} eventos em {_windowSeconds}s.",
                Fingerprint = $"{RuleId}:{message.CodigoJogo}"
            };
        }
    }
}
