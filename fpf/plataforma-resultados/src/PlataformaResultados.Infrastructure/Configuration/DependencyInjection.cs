using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PlataformaResultados.Application.Abstractions.Games;
using PlataformaResultados.Infrastructure.Messaging;
using PlataformaResultados.Infrastructure.Persistence;
using PlataformaResultados.Infrastructure.Repositories;
using RabbitMQ.Client;

namespace PlataformaResultados.Infrastructure.Configuration;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<ResultsDbContext>(options =>
        {
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"));
        });

        services.AddScoped<IGameRepository, GameRepository>();

        //services.AddSingleton<IConnectionFactory>(_ =>
        //    new ConnectionFactory
        //    {
        //        HostName = configuration["RabbitMq:HostName"] ?? "localhost",
        //        Port = int.TryParse(configuration["RabbitMq:Port"], out var port) ? port : 5672,
        //        UserName = configuration["RabbitMq:UserName"] ?? "guest",
        //        Password = configuration["RabbitMq:Password"] ?? "guest"
        //    });

        //services.AddScoped<IGameEventPublisher, RabbitMqGameEventPublisher>();
        services.AddSingleton<IGameEventPublisher, KafkaGameEventPublisher>();

        return services;
    }
}