namespace alertas_service.Messages
{
    public sealed class JogoEventMessage
    {
        public Guid EventId { get; set; }
        public int EventVersion { get; set; }
        public string Source { get; set; } = string.Empty;

        public string TipoEvento { get; set; } = string.Empty;
        public string CodigoJogo { get; set; } = string.Empty;
        public DateTime DataHora { get; set; }

        public string EquipaCasa { get; set; } = string.Empty;
        public string EquipaFora { get; set; } = string.Empty;
        public string Competicao { get; set; } = string.Empty;

        public int Estado { get; set; }
        public int GolosCasa { get; set; }
        public int GolosFora { get; set; }

        public DateTime Timestamp { get; set; }
    }
}
