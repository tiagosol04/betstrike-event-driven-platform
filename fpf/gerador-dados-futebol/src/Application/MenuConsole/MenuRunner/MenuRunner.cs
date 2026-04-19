using GeradorDadosFutebol.Application.CurrentMatchdayStore;
using GeradorDadosFutebol.Application.MenuConsole.MenuRunner;
using GeradorDadosFutebol.Application.Services.GenerateFixtureService;
using GeradorDadosFutebol.Application.Services.PublishMatchdayScheduleService;
using GeradorDadosFutebol.Application.Services.SimulateMatchdayService;
using GeradorDadosFutebol.Domain.Entities;
using GeradorDadosFutebol.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace GeradorDadosFutebol.Application.MenuRunner;

public class MenuRunner : IMenuRunner
{
    private readonly IServiceProvider _provider;
    private readonly JornadaAtualContexto _contexto;

    public MenuRunner(IServiceProvider provider, JornadaAtualContexto contexto)
    {
        _provider = provider;
        _contexto = contexto;
    }

    public async Task RunAsync()
    {
        var running = true;

        while (running)
        {
            MostrarCabecalho();
            MostrarOpcoes();

            var option = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(option))
            {
                Console.WriteLine("Sem input disponível. A terminar aplicação.");
                break;
            }

            switch (option)
            {
                case "1":
                    await GerarNovaJornadaAsync();
                    break;

                case "2":
                    VerJornadaAtual();
                    break;

                case "3":
                    await PublicarJornadaAtualAsync();
                    break;

                case "4":
                    await SimularJornadaAtualAsync();
                    break;

                case "5":
                    await ExecutarFluxoCompletoAsync();
                    break;

                case "0":
                    running = false;
                    break;

                default:
                    Console.WriteLine("Opção inválida.");
                    break;
            }
        }
    }

    private void MostrarCabecalho()
    {
        Console.WriteLine();
        Console.WriteLine("=== GERADOR DE DADOS DE FUTEBOL ===");
        Console.WriteLine($"Jornada atual: {(_contexto.Jornada?.Numero.ToString() ?? "Nenhuma")}");
        Console.WriteLine($"Estado: {_contexto.Estado}");
        Console.WriteLine();
    }

    private void MostrarOpcoes()
    {
        Console.WriteLine("1 - Gerar nova jornada");
        Console.WriteLine("2 - Ver jornada atual");
        Console.WriteLine("3 - Publicar jornada atual");
        Console.WriteLine("4 - Simular jornada atual");
        Console.WriteLine("5 - Fluxo completo");
        Console.WriteLine("0 - Sair");
        Console.Write("Opção: ");
    }

    private async Task GerarNovaJornadaAsync()
    {
        Console.Write("Ano (2025-2100): ");
        var inputAno = Console.ReadLine();

        if (!int.TryParse(inputAno, out var ano) || ano < 2025 || ano > 2100)
        {
            Console.WriteLine("Ano inválido.");
            return;
        }

        Console.Write("Número da jornada (1-34): ");
        var inputJornada = Console.ReadLine();

        if (!int.TryParse(inputJornada, out var numeroJornada) || numeroJornada < 1 || numeroJornada > 34)
        {
            Console.WriteLine("Número da jornada inválido.");
            return;
        }

        var fixtureService = _provider.GetRequiredService<IGenerateFixtureService>();
        var jornada = fixtureService.GerarJornada(ano, numeroJornada);

        _contexto.Definir(jornada);

        Console.WriteLine($"Jornada {numeroJornada} de {ano} gerada com sucesso.");
        await Task.CompletedTask;
    }

    private void VerJornadaAtual()
    {
        if (_contexto.Jornada is null)
        {
            Console.WriteLine("Nenhuma jornada gerada.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine($"Jornada {_contexto.Jornada.Numero}");
        Console.WriteLine("------------------------------------------------------------");

        foreach (var jogo in _contexto.Jornada.Jogos)
        {
            Console.WriteLine(
                $"{jogo.Codigo} | {jogo.Data:yyyy-MM-dd} {jogo.HoraInicio} | " +
                $"{jogo.EquipaCasa.Nome} vs {jogo.EquipaFora.Nome} | Estado={(int)jogo.Estado}");
        }
    }

    private async Task PublicarJornadaAtualAsync()
    {
        if (_contexto.Jornada is null || _contexto.Estado != EstadoJornada.Gerada)
        {
            Console.WriteLine("Jornada inválida para publicação.");
            return;
        }

        var publishService = _provider.GetRequiredService<IPublishMatchdayScheduleService>();

        try
        {
            await publishService.PublicarJornadaAsync(_contexto.Jornada, CancellationToken.None);
            _contexto.MarcarComoPublicada();
            Console.WriteLine("Jornada publicada com sucesso.");
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            Console.WriteLine("A jornada já parece estar publicada na Plataforma de Resultados.");
            _contexto.MarcarComoPublicada();
        }
    }

    private async Task SimularJornadaAtualAsync()
    {
        if (_contexto.Jornada is null || _contexto.Estado != EstadoJornada.Publicada)
        {
            Console.WriteLine("Jornada inválida para simulação.");
            return;
        }

        var simulateService = _provider.GetRequiredService<ISimulateMatchdayService>();

        await simulateService.SimularJornadaAsync(_contexto.Jornada, CancellationToken.None);

        _contexto.MarcarComoSimulada();

        Console.WriteLine("Simulação concluída.");
    }

    private async Task ExecutarFluxoCompletoAsync()
    {
        if (_contexto.Jornada is null)
        {
            Console.WriteLine("Nenhuma jornada gerada.");
            return;
        }

        var publishService = _provider.GetRequiredService<IPublishMatchdayScheduleService>();
        var simulateService = _provider.GetRequiredService<ISimulateMatchdayService>();

        if (_contexto.Estado == EstadoJornada.Gerada)
        {
            await publishService.PublicarJornadaAsync(_contexto.Jornada, CancellationToken.None);
            _contexto.MarcarComoPublicada();
            Console.WriteLine("Jornada publicada.");
        }

        if (_contexto.Estado == EstadoJornada.Publicada)
        {
            await simulateService.SimularJornadaAsync(_contexto.Jornada, CancellationToken.None);
            _contexto.MarcarComoSimulada();
            Console.WriteLine("Jornada simulada.");
        }

        if (_contexto.Estado == EstadoJornada.Simulada)
        {
            Console.WriteLine("Fluxo completo concluído.");
        }
    }
}