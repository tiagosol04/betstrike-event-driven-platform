using analytics_service.Consumers;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHostedService<KafkaJogosAnalyticsConsumer>();
builder.Services.AddHostedService<KafkaApostasAnalyticsConsumer>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpMetrics();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "betstrike-analytics-service",
    timestamp = DateTime.UtcNow
}));

app.MapMetrics("/metrics");

app.Run();