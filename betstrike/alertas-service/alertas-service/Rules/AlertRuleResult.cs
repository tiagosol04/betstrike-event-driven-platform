using alertas_service.Models;

namespace alertas_service.Rules
{
    public sealed class AlertRuleResult
    {
        public string RuleId { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public AlertSeverity Severidade { get; set; }
        public string Mensagem { get; set; } = string.Empty;
        public string CodigoJogo { get; set; } = string.Empty;
        public string Competicao { get; set; } = string.Empty;
        public string Fingerprint { get; set; } = string.Empty;
    }
}
