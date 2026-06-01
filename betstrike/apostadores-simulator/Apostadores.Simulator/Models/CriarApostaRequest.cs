namespace Apostadores.Simulator.Models;

public sealed class CriarApostaRequest
{
    public int UtilizadorId { get; set; }
    public string CodigoJogo { get; set; } = string.Empty;
    public string TipoAposta { get; set; } = string.Empty;
    public decimal ValorApostado { get; set; }
    public decimal OddMomento { get; set; }
}