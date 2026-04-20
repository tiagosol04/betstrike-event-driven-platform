using Microsoft.EntityFrameworkCore;
using Prometheus;
using PlataformaResultados.Application.Configuration;
using PlataformaResultados.Infrastructure.Configuration;
using PlataformaResultados.Infrastructure.Persistence;
using PlataformaResultados.Presentation.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ResultsDbContext>();
    dbContext.Database.Migrate();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpMetrics();

app.UseHttpsRedirection();

app.MapControllers();
app.MapMetrics("/metrics");

app.Run();