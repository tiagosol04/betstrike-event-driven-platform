namespace Apostadores.Simulator.Services;

public sealed class SimulatorOptions
{
    public bool Enabled { get; set; } = true;

    public bool AutoMode { get; set; } = true;
    public string Mode { get; set; } = "Demo";

    public string BaseUrl { get; set; } = "http://localhost:8081";

    public int NumberOfFakeUsers { get; set; } = 30;

    public int MinDelaySeconds { get; set; } = 1;
    public int MaxDelaySeconds { get; set; } = 5;

    public decimal MinStake { get; set; } = 1;
    public decimal MaxStake { get; set; } = 50;

    public int MaxBetsPerMinute { get; set; } = 30;

    public bool AllowLiveBets { get; set; } = true;

    public SimulatorEndpoints Endpoints { get; set; } = new();
}

public sealed class SimulatorEndpoints
{
    public string Jogos { get; set; } = "/api/jogos";
    public string Utilizadores { get; set; } = "/api/utilizadores";
    public string CriarUtilizador { get; set; } = "/api/utilizadores";
    public string CriarAposta { get; set; } = "/api/apostas";
    public string Odds { get; set; } = "/api/Odds?codigoJogo={codigoJogo}";
}