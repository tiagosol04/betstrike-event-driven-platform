using System.ComponentModel.DataAnnotations;

namespace gestor_apostas.Dtos.Utilizadores
{
    // ==================== REQUESTS ====================

    public class CriarUtilizadorRequest
    {
        [Required(ErrorMessage = "O nome é obrigatório.")]
        [StringLength(100, ErrorMessage = "O nome não pode exceder 100 caracteres.")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "O email é obrigatório.")]
        [EmailAddress(ErrorMessage = "Formato de email inválido.")]
        public string Email { get; set; } = string.Empty;
    }

    // ==================== RESPONSES ====================

    public class UtilizadorResponse
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime DataRegisto { get; set; }
        public decimal? SaldoAtual { get; set; }
    }
}
