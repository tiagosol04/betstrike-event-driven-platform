using System.ComponentModel.DataAnnotations;

namespace gestor_apostas.Dtos.Jogos
{
    // ==================== REQUESTS ====================

    /// <summary>DTO para criar um novo jogo (recebido da Plataforma de Resultados)</summary>
    public class CriarJogoRequest
    {
        /// <summary>Código único no formato FUT-AAAA-JJNN</summary>
        [Required(ErrorMessage = "O código do jogo é obrigatório.")]
        public string CodigoJogo { get; set; } = string.Empty;

        [Required(ErrorMessage = "A data e hora são obrigatórias.")]
        public DateTime DataHora { get; set; }

        [Required(ErrorMessage = "A equipa da casa é obrigatória.")]
        public string EquipaCasa { get; set; } = string.Empty;

        [Required(ErrorMessage = "A equipa de fora é obrigatória.")]
        public string EquipaFora { get; set; } = string.Empty;

        /// <summary>Tipo de competição (ex: "Primeira Liga")</summary>
        public string Competicao { get; set; } = "Primeira Liga";
    }

    /// <summary>DTO para atualizar estado e marcador de um jogo</summary>
    public class AtualizarJogoRequest
    {
        /// <summary>Novo estado do jogo (1-5)</summary>
        [Required(ErrorMessage = "O estado é obrigatório.")]
        [Range(1, 5, ErrorMessage = "O estado deve estar entre 1 e 5.")]
        public int Estado { get; set; }

        /// <summary>Golos da equipa da casa (opcional, para atualizações de marcador)</summary>
        public int? GolosCasa { get; set; }

        /// <summary>Golos da equipa visitante (opcional)</summary>
        public int? GolosFora { get; set; }
    }

    // ==================== RESPONSES ====================

    /// <summary>DTO de resposta com dados de um jogo</summary>
    public class JogoResponse
    {
        public int Id { get; set; }
        public string CodigoJogo { get; set; } = string.Empty;
        public DateTime DataHora { get; set; }
        public string EquipaCasa { get; set; } = string.Empty;
        public string EquipaFora { get; set; } = string.Empty;
        public string Competicao { get; set; } = string.Empty;
        public int Estado { get; set; }
        public string EstadoDescricao { get; set; } = string.Empty;
    }

    /// <summary>DTO de resposta com dados completos de um jogo (inclui info de apostas)</summary>
    public class JogoDetalheResponse : JogoResponse
    {
        public int NumeroApostasPendentes { get; set; }
        public decimal VolumeTotalApostado { get; set; }
    }
}
