using alertas_service.Services;

namespace alertas_service.Rules
{
    public sealed class AlertEvaluationContext
    {
        public required GameStateStore GameStateStore { get; init; }
        public required DateTime NowUtc { get; init; }
    }
}
