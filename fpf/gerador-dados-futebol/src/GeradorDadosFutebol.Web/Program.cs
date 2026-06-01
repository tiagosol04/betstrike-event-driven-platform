using GeradorDadosFutebol.Application;
using GeradorDadosFutebol.Application.CurrentMatchdayStore;
using GeradorDadosFutebol.Application.Services.GameCodeGenerator;
using GeradorDadosFutebol.Application.Services.GameSimulationService;
using GeradorDadosFutebol.Application.Services.GenerateFixtureService;
using GeradorDadosFutebol.Application.Services.PublishMatchdayScheduleService;
using GeradorDadosFutebol.Application.Services.SimulateMatchdayService;
using GeradorDadosFutebol.Domain.Entities;
using GeradorDadosFutebol.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

builder.Services.AddScoped<IGameCodeGenerator, GameCodeGenerator>();
builder.Services.AddScoped<IGenerateFixtureService, GenerateFixtureService>();
builder.Services.AddScoped<IPublishMatchdayScheduleService, PublishMatchdayScheduleService>();
builder.Services.AddScoped<IGameSimulationService, GameSimulationService>();
builder.Services.AddScoped<ISimulateMatchdayService, SimulateMatchdayService>();

builder.Services.AddSingleton<ICurrentMatchdayStore, CurrentMatchdayStore>();
builder.Services.AddSingleton<JornadaAtualContexto>();

builder.Services.AddHttpClient("BetStrikeApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["BetStrikeApi:BaseUrl"]!);
    client.Timeout     = TimeSpan.FromSeconds(10);
});

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.MapRazorPages();

app.Run();