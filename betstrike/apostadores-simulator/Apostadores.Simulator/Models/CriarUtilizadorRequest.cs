namespace Apostadores.Simulator.Models;

public sealed class CriarUtilizadorRequest
{
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal SaldoInicial { get; set; }
}