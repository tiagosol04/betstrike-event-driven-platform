using GeradorDadosFutebol.Application.CurrentMatchdayStore;
using GeradorDadosFutebol.Application.MenuConsole.CommandRunner;
using GeradorDadosFutebol.Application.MenuConsole.MenuRunner;
using GeradorDadosFutebol.Application.MenuRunner;
using GeradorDadosFutebol.Application.Services.GameCodeGenerator;
using GeradorDadosFutebol.Application.Services.GameSimulationService;
using GeradorDadosFutebol.Application.Services.GenerateFixtureService;
using GeradorDadosFutebol.Application.Services.PublishMatchdayScheduleService;
using GeradorDadosFutebol.Application.Services.SimulateMatchdayService;
using GeradorDadosFutebol.Domain.Entities;
using GeradorDadosFutebol.Infrastructure.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        services.AddScoped<IGameCodeGenerator, GameCodeGenerator>();
        services.AddScoped<IGenerateFixtureService, GenerateFixtureService>();
        services.AddScoped<IPublishMatchdayScheduleService, PublishMatchdayScheduleService>();
        services.AddScoped<IGameSimulationService, GameSimulationService>();
        services.AddScoped<ISimulateMatchdayService, SimulateMatchdayService>();

        services.AddScoped<IMenuRunner, MenuRunner>();
        services.AddScoped<ICommandRunner, CommandRunner>();

        services.AddSingleton<ICurrentMatchdayStore, CurrentMatchdayStore>();
        services.AddSingleton<JornadaAtualContexto>();

        //services.AddScoped<IResultadosApiClient, FakeResultadosApiClient>();
        services.AddInfrastructure(context.Configuration);
    })
    .Build();

using var scope = host.Services.CreateScope();

//var runner = scope.ServiceProvider.GetRequiredService<IMenuRunner>();
//await runner.RunAsync();

if (args.Length == 0)
{
    var menuRunner = scope.ServiceProvider.GetRequiredService<IMenuRunner>();
    await menuRunner.RunAsync();
}
else
{
    var commandRunner = scope.ServiceProvider.GetRequiredService<ICommandRunner>();
    await commandRunner.RunAsync(args);
}

