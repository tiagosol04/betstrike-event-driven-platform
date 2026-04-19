using System.ComponentModel.DataAnnotations;

namespace gestor_apostas.Dtos.Apostas
{
    // ==================== REQUESTS ====================

    /// <summary>DTO para registar uma nova aposta</summary>
    public class CriarApostaRequest
    {
        /// <summary>Código do jogo (FUT-AAAA-JJNN)</summary>
        [Required(ErrorMessage = "O código do jogo é obrigatório.")]
        public string CodigoJogo { get; set; } = string.Empty;

        /// <summary>ID do utilizador</summary>
        [Required(ErrorMessage = "O ID do utilizador é obrigatório.")]
        public int UtilizadorId { get; set; }

        /// <summary>Tipo de aposta: "1" (casa), "X" (empate), "2" (fora)</summary>
        [Required(ErrorMessage = "O tipo de aposta é obrigatório.")]
        public string TipoAposta { get; set; } = string.Empty;

        /// <summary>Valor a apostar em euros (> 0)</summary>
        [Required(ErrorMessage = "O valor apostado é obrigatório.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "O valor apostado deve ser maior que zero.")]
        public decimal ValorApostado { get; set; }

        /// <summary>Odd atual no momento do registo (> 1.0)</summary>
        [Required(ErrorMessage = "A odd é obrigatória.")]
        public decimal OddMomento { get; set; }
    }

    // ==================== RESPONSES ====================

    /// <summary>DTO de resposta com dados de uma aposta</summary>
    public class ApostaResponse
    {
        public int Id { get; set; }
        public int JogoId { get; set; }
        public string? CodigoJogo { get; set; }
        public int UtilizadorId { get; set; }
        public string TipoAposta { get; set; } = string.Empty;
        public decimal ValorApostado { get; set; }
        public decimal OddMomento { get; set; }
        public int EstadoAposta { get; set; }
        public string EstadoApostaDescricao { get; set; } = string.Empty;
        public DateTime DataHora { get; set; }
        public decimal PremioPotencial { get; set; }
    }
}
