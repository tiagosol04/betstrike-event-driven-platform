using Microsoft.Extensions.DependencyInjection;
using PlataformaResultados.Application.Services.GameService;

namespace PlataformaResultados.Application.Configuration;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IGameService, GameService>();
        return services;
    }
}