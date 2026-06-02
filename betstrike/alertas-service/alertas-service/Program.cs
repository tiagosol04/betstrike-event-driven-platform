using alertas_service.Consumers;
using alertas_service.Metrics;
using alertas_service.Rules;
using alertas_service.Services;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<AlertStore>();
builder.Services.AddSingleton<GameStateStore>();
builder.Services.AddSingleton<AlertEngine>();

builder.Services.AddSingleton<IAlertRule, HighKafkaLatencyRule>();
builder.Services.AddSingleton<IAlertRule, StateRegressionRule>();
builder.Services.AddSingleton<IAlertRule, UpdateAfterFinalizedRule>();
builder.Services.AddSingleton<IAlertRule, DuplicateFinalizedEventRule>();
builder.Services.AddSingleton<IAlertRule, HighScoringMatchRule>();
builder.Services.AddSingleton<IAlertRule, LargeGoalDifferenceRule>();
builder.Services.AddSingleton<IAlertRule, EventStormRule>();

builder.Services.AddHostedService<KafkaJogosAlertasConsumer>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpMetrics();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "betstrike-alertas-service",
    timestamp = DateTime.UtcNow
}));

app.MapGet("/api/alertas", (AlertStore store) =>
{
    return Results.Ok(store.GetAll());
});

app.MapGet("/api/alertas/ativos", (AlertStore store) =>
{
    return Results.Ok(store.GetAtivos());
});

app.MapPost("/api/alertas/{id:guid}/ack", (Guid id, AlertStore store) =>
{
    return store.Acknowledge(id)
        ? Results.NoContent()
        : Results.NotFound();
});

app.MapPost("/api/alertas/{id:guid}/resolve", (Guid id, AlertStore store) =>
{
    return store.Resolve(id)
        ? Results.NoContent()
        : Results.NotFound();
});

app.MapDelete("/api/alertas", (AlertStore store) =>
{
    store.Clear();
    return Results.NoContent();
});

app.MapPost("/api/grafana-webhook", async (HttpRequest req, ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("GrafanaWebhook");
    using var reader = new StreamReader(req.Body);
    var body = await reader.ReadToEndAsync();
    logger.LogInformation("[Grafana Webhook] Notificacao recebida: {Body}", body);
    AlertasMetrics.GrafanaNotificacoesTotal.Inc();
    return Results.Ok();
});

app.MapMetrics("/metrics");

app.Run();