using alertas_service.Messages;

namespace alertas_service.Rules
{
    public interface IAlertRule
    {
        string RuleId { get; }

        IEnumerable<AlertRuleResult> Evaluate(
            JogoEventMessage message,
            AlertEvaluationContext context);
    }
}
