using System.ComponentModel.DataAnnotations;

namespace gestor_apostas.Dtos.Resultados
{
    // ==================== REQUESTS ====================

    /// <summary>DTO para inserir o resultado final de um jogo</summary>
    public class CriarResultadoRequest
    {
        [Required(ErrorMessage = "O código do jogo é obrigatório.")]
        public string CodigoJogo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Os golos da casa são obrigatórios.")]
        [Range(0, int.MaxValue, ErrorMessage = "Os golos não podem ser negativos.")]
        public int GolosCasa { get; set; }

        [Required(ErrorMessage = "Os golos de fora são obrigatórios.")]
        [Range(0, int.MaxValue, ErrorMessage = "Os golos não podem ser negativos.")]
        public int GolosFora { get; set; }
    }

    // ==================== RESPONSES ====================

    /// <summary>DTO de resposta com resultado de um jogo</summary>
    public class ResultadoResponse
    {
        public int Id { get; set; }
        public int JogoId { get; set; }
        public string CodigoJogo { get; set; } = string.Empty;
        public int GolosCasa { get; set; }
        public int GolosFora { get; set; }
        public DateTime UltimaAtualizacao { get; set; }

        /// <summary>Descrição legível: "2-1"</summary>
        public string Marcador => $"{GolosCasa}-{GolosFora}";
    }
}
