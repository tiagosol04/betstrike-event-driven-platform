using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace gestor_apostas.Dtos.Odds
{
    public class OddsResponse
    {
        public string  CodigoJogo { get; init; } = string.Empty;
        public decimal OddCasa    { get; init; }
        public decimal OddEmpate  { get; init; }
        public decimal OddFora    { get; init; }
    }

    public class OddsLoteRequest
    {
        [Required]
        public List<string> CodigosJogo { get; init; } = new();
    }
}
