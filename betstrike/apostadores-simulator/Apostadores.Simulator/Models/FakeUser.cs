namespace Apostadores.Simulator.Models;

public sealed class FakeUser
{
    public int UtilizadorId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public FakeUserProfile Profile { get; set; }
}