using Apostadores.Simulator.Services;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<SimulatorOptions>(
    builder.Configuration.GetSection("Simulator"));

builder.Services.AddHttpClient<GestorApostasClient>();

builder.Services.AddSingleton<FakeUserFactory>();
builder.Services.AddSingleton<BettingStrategy>();
builder.Services.AddSingleton<SimpleRateLimiter>();

builder.Services.AddHostedService<BettingSimulationWorker>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "apostadores-simulator",
    timestamp = DateTime.UtcNow
}));

app.MapMetrics("/metrics");

app.Run();