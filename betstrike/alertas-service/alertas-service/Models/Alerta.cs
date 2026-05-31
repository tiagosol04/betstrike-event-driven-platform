namespace alertas_service.Models
{
    public class Alerta
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string RuleId { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public AlertSeverity Severidade { get; set; }
        public AlertStatus Status { get; set; } = AlertStatus.Ativo;

        public string Mensagem { get; set; } = string.Empty;
        public string CodigoJogo { get; set; } = string.Empty;
        public string Competicao { get; set; } = string.Empty;

        public string Fingerprint { get; set; } = string.Empty;

        public DateTime CriadoEmUtc { get; set; } = DateTime.UtcNow;
        public DateTime? ReconhecidoEmUtc { get; set; }
        public DateTime? ResolvidoEmUtc { get; set; }
    }
}
