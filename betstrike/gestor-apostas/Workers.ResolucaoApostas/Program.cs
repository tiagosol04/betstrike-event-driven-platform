using Workers.ResolucaoApostas;
using GestorApostas.Infrastructure.Extensions;
using Workers.ResolucaoApostas;
using BetStrike.Workers.ResolucaoApostas;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddGestorApostasWorkerServices(builder.Configuration);

builder.Services.AddHostedService<Worker>();

var host = builder.Build();

host.Run();