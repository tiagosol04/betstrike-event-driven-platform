namespace GestorApostas.Domain.Entities
{
    // Resultado: null=Pendente  1=Ganha  0=Perdida  2=Anulada(jogo cancelado)
    public class MultiplaSelecao
    {
        public int     Id          { get; set; }
        public int     MultiplaId  { get; set; }
        public int     JogoId      { get; set; }
        public string  CodigoJogo  { get; set; } = "";
        public string  TipoAposta  { get; set; } = "";
        public decimal OddMomento  { get; set; }
        public int?    Resultado   { get; set; }
    }
}
