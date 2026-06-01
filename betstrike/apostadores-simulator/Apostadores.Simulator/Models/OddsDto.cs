namespace Apostadores.Simulator.Models
{
    public sealed class OddsDto
    {
        public string CodigoJogo { get; set; } = string.Empty;
        public decimal OddCasa { get; set; }
        public decimal OddEmpate { get; set; }
        public decimal OddFora { get; set; }
    }
}
