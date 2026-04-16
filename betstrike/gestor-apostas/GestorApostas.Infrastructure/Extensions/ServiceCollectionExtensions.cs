using GestorApostas.Application.Interfaces;
using GestorApostas.Application.Services;
using GestorApostas.Infrastructure.Data;
using GestorApostas.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace GestorApostas.Infrastructure.Extensions
{
    /// <summary>
    /// Extensão para registar todos os serviços e repositórios no container de DI.
    /// Chamado uma vez no Program.cs para manter tudo organizado.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddGestorApostasServices(this IServiceCollection services)
        {
            // === Infrastructure (Data Access) ===
            services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();

            // === Repositories (acesso a SPs) ===
            services.AddScoped<IJogoRepository, JogoRepository>();
            services.AddScoped<IApostaRepository, ApostaRepository>();
            services.AddScoped<IResultadoRepository, ResultadoRepository>();
            services.AddScoped<IUtilizadorRepository, UtilizadorRepository>();
            services.AddScoped<IEstatisticaRepository, EstatisticaRepository>();

            // === Application Services (lógica de negócio) ===
            services.AddScoped<IJogoService, JogoService>();
            services.AddScoped<IApostaService, ApostaService>();
            services.AddScoped<IResultadoService, ResultadoService>();
            services.AddScoped<IUtilizadorService, UtilizadorService>();
            services.AddScoped<IEstatisticaService, EstatisticaService>();

            return services;
        }
    }
}
