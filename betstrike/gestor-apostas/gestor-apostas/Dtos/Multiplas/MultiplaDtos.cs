using System.ComponentModel.DataAnnotations;

namespace gestor_apostas.Dtos.Multiplas
{
    // ── Requests ─────────────────────────────────────────────────

    public class CriarMultiplaRequest
    {
        [Required]
        public int UtilizadorId { get; set; }

        [Required, Range(0.01, double.MaxValue)]
        public decimal ValorApostado { get; set; }

        [Required, MinLength(2), MaxLength(10)]
        public List<SelecaoRequest> Selecoes { get; set; } = new();
    }

    public class SelecaoRequest
    {
        [Required]
        public string CodigoJogo { get; set; } = "";

        [Required]
        public string TipoAposta { get; set; } = "";   // "1" | "X" | "2"

        [Required, Range(1.01, double.MaxValue)]
        public decimal OddMomento { get; set; }
    }

    // ── Responses ─────────────────────────────────────────────────

    public class MultiplaResponse
    {
        public int               Id              { get; set; }
        public int               UtilizadorId    { get; set; }
        public decimal           ValorApostado   { get; set; }
        public decimal           OddCombinada    { get; set; }
        public decimal           PremioPotencial { get; set; }
        public int               Estado          { get; set; }
        public string            EstadoDescricao { get; set; } = "";
        public DateTime          DataHora        { get; set; }
        public List<SelecaoResponse> Selecoes    { get; set; } = new();
    }

    public class SelecaoResponse
    {
        public int     Id          { get; set; }
        public string  CodigoJogo  { get; set; } = "";
        public string  TipoAposta  { get; set; } = "";
        public decimal OddMomento  { get; set; }
        public int?    Resultado   { get; set; }  // null=Pendente 1=Ganha 0=Perdida 2=Anulada
        public string  ResultadoDescricao { get; set; } = "";
    }
}
