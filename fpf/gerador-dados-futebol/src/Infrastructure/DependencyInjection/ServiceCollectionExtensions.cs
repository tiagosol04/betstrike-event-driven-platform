using GeradorDadosFutebol.Infrastructure.Client;
using GeradorDadosFutebol.Application.Dtos;
using GeradorDadosFutebol.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using GeradorDadosFutebol.Application.Services;

namespace GeradorDadosFutebol.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        var section = configuration.GetSection("ResultadosApi");
        services.Configure<ResultadosApiOptions>(section);

        var baseUrl = section["BaseUrl"];

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("ResultadosApi:BaseUrl é obrigatória.");
        }

        services.AddHttpClient<IResultadosApiClient, ResultadosApiClient>(client =>
        {
            client.BaseAddress = new Uri(baseUrl);
        });

        return services;
    }
}