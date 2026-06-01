namespace GestorApostas.Domain.Events
{
    /// <summary>
    /// Mensagem que chega via RabbitMQ da Plataforma de Resultados.
    /// Representa qualquer evento relacionado com um jogo:
    /// criação, atualização de estado, atualização de marcador, finalização.
    /// 
    /// O campo TipoEvento indica o que aconteceu:
    ///   "jogo.criado"     → novo jogo agendado
    ///   "jogo.atualizado" → estado ou marcador mudou
    ///   "jogo.finalizado" → jogo terminou (estado = 3)
    /// </summary>
    public class JogoEventMessage
    {
        /// <summary>Tipo de evento: "jogo.criado", "jogo.atualizado", "jogo.finalizado"</summary>
        public string TipoEvento { get; set; } = string.Empty;

        /// <summary>Código único do jogo (FUT-AAAA-JJNN)</summary>
        public string CodigoJogo { get; set; } = string.Empty;

        /// <summary>Data e hora de início</summary>
        public DateTime DataHora { get; set; }

        /// <summary>Equipa da casa</summary>
        public string EquipaCasa { get; set; } = string.Empty;

        /// <summary>Equipa visitante</summary>
        public string EquipaFora { get; set; } = string.Empty;

        /// <summary>Competição (ex: "Primeira Liga")</summary>
        public string Competicao { get; set; } = string.Empty;

        /// <summary>Estado do jogo (1-5)</summary>
        public int Estado { get; set; }

        /// <summary>Golos da equipa da casa (pode ser null se ainda não começou)</summary>
        public int? GolosCasa { get; set; }

        /// <summary>Golos da equipa visitante</summary>
        public int? GolosFora { get; set; }

        /// <summary>Timestamp de quando o evento foi gerado</summary>
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        //KAFKA
        public Guid EventId { get; set; }
        public int EventVersion { get; set; }
        public string Source { get; set; } = string.Empty;
    }
}
