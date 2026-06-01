using BetStrike.Workers.ResolucaoApostas;
using GestorApostas.Infrastructure.Extensions;
using Microsoft.AspNetCore.Builder;
using Prometheus;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGestorApostasWorkerServices(builder.Configuration);
builder.Services.AddHostedService<Worker>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "worker-resolucao-apostas",
    timestamp = DateTime.UtcNow
}));

app.MapMetrics("/metrics");

app.Run();