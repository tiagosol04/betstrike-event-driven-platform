using GestorApostas.Application.IRepository;
using GestorApostas.Application.Services.ApostaService;
using GestorApostas.Application.Services.EstatisticaService;
using GestorApostas.Application.Services.JogoService;
using GestorApostas.Application.Services.MultiplaService;
using GestorApostas.Application.Services.OddsService;
using GestorApostas.Application.Services.ResolverApostasJogo;
using GestorApostas.Application.Services.ResultadoService;
using GestorApostas.Application.Services.UtilizadorService;
using GestorApostas.Infrastructure.Data;
using GestorApostas.Infrastructure.Messaging;
using GestorApostas.Infrastructure.Repositories;
using GestorApostas.Infrastructure.Repositories.InMemory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using GestorApostas.Application.Messaging;

namespace GestorApostas.Infrastructure.Extensions
{
    public static class ServiceCollectionExtensions
    {
        private const string ApostasConnectionStringName = "ApostasDB";

        public static IServiceCollection AddGestorApostasServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddRepositories(configuration);
            services.AddApplicationServices();
            services.AddRabbitMqMessaging(configuration);
            services.AddKafkaMessaging(configuration);

            return services;
        }

        private static IServiceCollection AddRepositories(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString(ApostasConnectionStringName);
            var usarBaseDeDados = !string.IsNullOrWhiteSpace(connectionString);

            if (usarBaseDeDados)
            {
                services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
                services.AddScoped<IJogoRepository, JogoRepository>();
                services.AddScoped<IApostaRepository, ApostaRepository>();
                services.AddScoped<IResultadoRepository, ResultadoRepository>();
                services.AddScoped<IUtilizadorRepository, UtilizadorRepository>();
                services.AddScoped<IEstatisticaRepository, EstatisticaRepository>();
                services.AddScoped<IMultiplaRepository, MultiplaRepository>();
            }
            else
            {
                services.AddSingleton<IJogoRepository, InMemoryJogoRepository>();
                services.AddSingleton<IApostaRepository, InMemoryApostaRepository>();
                services.AddSingleton<IResultadoRepository, InMemoryResultadoRepository>();
                services.AddSingleton<IUtilizadorRepository, InMemoryUtilizadorRepository>();
                services.AddSingleton<IEstatisticaRepository, InMemoryEstatisticaRepository>();
            }

            return services;
        }

        private static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddScoped<IMultiplaService, MultiplaService>();
            services.AddScoped<IJogoService, JogoService>();
            services.AddScoped<IApostaService, ApostaService>();
            services.AddScoped<IResultadoService, ResultadoService>();
            services.AddScoped<IUtilizadorService, UtilizadorService>();
            services.AddScoped<IEstatisticaService, EstatisticaService>();
            services.AddScoped<IOddsService, OddsService>();
            services.AddScoped<IResolverApostasJogo, ResolverApostasJogo>();

            return services;
        }

        private static IServiceCollection AddRabbitMqMessaging(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var rabbitMqEnabled = configuration.GetValue<bool>("RabbitMQ:Enabled");
            var rabbitMqHost = configuration["RabbitMQ:HostName"];

            if (!rabbitMqEnabled || string.IsNullOrWhiteSpace(rabbitMqHost))
            {
                return services;
            }

            services.AddSingleton<IRabbitMqConnection, RabbitMqConnection>();
            services.AddSingleton<IResolverApostasJobPublisher, RabbitMqResolverApostasJobPublisher>();

            //services.AddHostedService<GameEventConsumerService>();

            return services;
        }

        private static IServiceCollection AddKafkaMessaging(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var kafkaEnabled = configuration.GetValue<bool>("Kafka:Enabled");
            var bootstrapServers = configuration["Kafka:BootstrapServers"];

            if (!kafkaEnabled || string.IsNullOrWhiteSpace(bootstrapServers))
            {
                services.AddSingleton<IApostaEventPublisher, NullApostaEventPublisher>();
                return services;
            }

            services.AddSingleton<IApostaEventPublisher, KafkaApostaEventPublisher>();

            services.AddHostedService<KafkaGameEventConsumerService>();

            return services;
        }

        public static IServiceCollection AddGestorApostasWorkerServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddRepositories(configuration);
            services.AddApplicationServices();
            services.AddSingleton<IApostaEventPublisher, NullApostaEventPublisher>();

            return services;
        }
    }
}