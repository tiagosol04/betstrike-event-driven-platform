using GestorApostas.Application.IRepository;
using GestorApostas.Application.Services;
using GestorApostas.Application.Services.ApostaService;
using GestorApostas.Application.Services.EstatisticaService;
using GestorApostas.Application.Services.JogoService;
using GestorApostas.Application.Services.ResultadoService;
using GestorApostas.Application.Services.UtilizadorService;
using GestorApostas.Infrastructure.Data;
using GestorApostas.Infrastructure.Messaging;
using GestorApostas.Infrastructure.Repositories;
using GestorApostas.Infrastructure.Repositories.InMemory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestorApostas.Infrastructure.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddGestorApostasServices(
            this IServiceCollection services, IConfiguration configuration)
        {
            // ===================================================
            // REPOSITORIES — InMemory ou SQL Server
            // ===================================================
            // Se existir ConnectionString "ApostasDB" → Dapper + SQL Server
            // Se não → InMemory (dev sem BD, dados perdem-se ao fechar)

            var usarBD = !string.IsNullOrEmpty(configuration.GetConnectionString("ApostasDB"));

            if (usarBD)
            {
                services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
                services.AddScoped<IJogoRepository, JogoRepository>();
                services.AddScoped<IApostaRepository, ApostaRepository>();
                services.AddScoped<IResultadoRepository, ResultadoRepository>();
                services.AddScoped<IUtilizadorRepository, UtilizadorRepository>();
                services.AddScoped<IEstatisticaRepository, EstatisticaRepository>();
            }
            else
            {
                // Singleton porque os dados vivem em memória partilhada
                services.AddSingleton<IJogoRepository, InMemoryJogoRepository>();
                services.AddSingleton<IApostaRepository, InMemoryApostaRepository>();
                services.AddSingleton<IResultadoRepository, InMemoryResultadoRepository>();
                services.AddSingleton<IUtilizadorRepository, InMemoryUtilizadorRepository>();
                services.AddSingleton<IEstatisticaRepository, InMemoryEstatisticaRepository>();
            }

            // ===================================================
            // APPLICATION SERVICES
            // ===================================================
            services.AddScoped<IJogoService, JogoService>();
            services.AddScoped<IApostaService, ApostaService>();
            services.AddScoped<IResultadoService, ResultadoService>();
            services.AddScoped<IUtilizadorService, UtilizadorService>();
            services.AddScoped<IEstatisticaService, EstatisticaService>();

            // ===================================================
            // RABBITMQ — consumer de eventos de jogos
            // ===================================================
            if (configuration.GetSection("RabbitMQ").Exists())
            {
                services.AddSingleton<IRabbitMqConnection, RabbitMqConnection>();
                services.AddHostedService<GameEventConsumerService>();
            }

            return services;
        }
    }
}
