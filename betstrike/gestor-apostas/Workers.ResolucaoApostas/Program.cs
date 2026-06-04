using BetStrike.Workers.ResolucaoApostas;
using GestorApostas.Application.Messaging;
using GestorApostas.Infrastructure.Extensions;
using GestorApostas.Infrastructure.Messaging;
using Microsoft.AspNetCore.Builder;
using Prometheus;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGestorApostasWorkerServices(builder.Configuration);
builder.Services.AddHostedService<Worker>();

// Registo do publisher para o endpoint de teste de prioridades
builder.Services.AddSingleton<IResolverApostasJobPublisher, RabbitMqResolverApostasJobPublisher>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "worker-resolucao-apostas",
    timestamp = DateTime.UtcNow
}));

app.MapMetrics("/metrics");

// Endpoint de teste de prioridades — permite publicar jobs com prioridade 1, 5 ou 9
// Uso: POST /test/publicar?codigoJogo=FUT-2026-0101&prioridade=9&estado=Finalizado
app.MapPost("/test/publicar", async (
    string codigoJogo,
    byte prioridade,
    string? estado,
    IResolverApostasJobPublisher publisher) =>
{
    if (string.IsNullOrWhiteSpace(codigoJogo))
        return Results.BadRequest(new { erro = "codigoJogo é obrigatório." });

    if (prioridade != PrioridadeJob.Baixa
        && prioridade != PrioridadeJob.Normal
        && prioridade != PrioridadeJob.Alta)
    {
        return Results.BadRequest(new
        {
            erro = $"Prioridade inválida: {prioridade}. Valores válidos: {PrioridadeJob.Baixa} (Baixa), {PrioridadeJob.Normal} (Normal), {PrioridadeJob.Alta} (Alta)."
        });
    }

    var estadoJogo = estado?.Trim().ToLowerInvariant() switch
    {
        "cancelado" => GestorApostas.Domain.Enums.EstadoJogo.Cancelado,
        _ => GestorApostas.Domain.Enums.EstadoJogo.Finalizado
    };

    await publisher.PublishAsync(
        codigoJogo,
        estadoJogo,
        golosCasa: null,
        golosFora: null,
        cancellationToken: default,
        prioridade: prioridade);

    return Results.Ok(new
    {
        codigoJogo,
        estadoJogo = estadoJogo.ToString(),
        prioridade,
        nivelPrioridade = PrioridadeJob.NomePrioridade(prioridade),
        exchange = ResolverApostasRabbitMqTopology.MainExchange,
        routingKey = ResolverApostasRabbitMqTopology.MainRoutingKey,
        timestamp = DateTime.UtcNow
    });
});

app.Run();
