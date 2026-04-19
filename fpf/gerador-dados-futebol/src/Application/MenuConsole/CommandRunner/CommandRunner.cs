using GeradorDadosFutebol.Application.Services.GenerateFixtureService;
using GeradorDadosFutebol.Application.Services.PublishMatchdayScheduleService;
using GeradorDadosFutebol.Application.Services.SimulateMatchdayService;
using GeradorDadosFutebol.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace GeradorDadosFutebol.Application.MenuConsole.CommandRunner
{
    public class CommandRunner : ICommandRunner
    {
        private readonly IServiceProvider _provider;
        private readonly JornadaAtualContexto _contexto;

        public CommandRunner(IServiceProvider provider, JornadaAtualContexto contexto)
        {
            _provider = provider;
            _contexto = contexto;
        }

        public async Task RunAsync(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("Sem comando.");
                return;
            }

            var command = args[0].ToLowerInvariant();

            switch (command)
            {
                case "gerar":
                    await GerarAsync(args);
                    break;

                case "publicar":
                    await PublicarAsync(args);
                    break;

                case "simular":
                    await SimularAsync(args);
                    break;

                case "fluxo":
                    await FluxoCompletoAsync(args);
                    break;

                default:
                    Console.WriteLine("Comando inválido.");
                    Console.WriteLine("Comandos: gerar <jornada> | publicar <jornada> | simular <jornada> | fluxo <jornada>");
                    break;
            }
        }

        private async Task GerarAsync(string[] args)
        {
            if (!TryGetNumeroJornada(args, out var numeroJornada))
                return;

            var fixtureService = _provider.GetRequiredService<IGenerateFixtureService>();
            var jornada = fixtureService.GerarJornada(numeroJornada);

            _contexto.Definir(jornada);

            Console.WriteLine($"Jornada {numeroJornada} gerada com sucesso.");
            await Task.CompletedTask;
        }

        private async Task PublicarAsync(string[] args)
        {
            if (!TryGetNumeroJornada(args, out var numeroJornada))
                return;

            var fixtureService = _provider.GetRequiredService<IGenerateFixtureService>();
            var publishService = _provider.GetRequiredService<IPublishMatchdayScheduleService>();

            var jornada = fixtureService.GerarJornada(numeroJornada);
            _contexto.Definir(jornada);

            await publishService.PublicarJornadaAsync(jornada, CancellationToken.None);
            _contexto.MarcarComoPublicada();

            Console.WriteLine($"Jornada {numeroJornada} publicada com sucesso.");
        }

        private async Task SimularAsync(string[] args)
        {
            if (!TryGetNumeroJornada(args, out var numeroJornada))
                return;

            var fixtureService = _provider.GetRequiredService<IGenerateFixtureService>();
            var simulateService = _provider.GetRequiredService<ISimulateMatchdayService>();

            var jornada = fixtureService.GerarJornada(numeroJornada);
            _contexto.Definir(jornada);

            await simulateService.SimularJornadaAsync(jornada, CancellationToken.None);
            _contexto.MarcarComoSimulada();

            Console.WriteLine($"Jornada {numeroJornada} simulada com sucesso.");
        }

        private async Task FluxoCompletoAsync(string[] args)
        {
            if (!TryGetNumeroJornada(args, out var numeroJornada))
                return;

            var fixtureService = _provider.GetRequiredService<IGenerateFixtureService>();
            var publishService = _provider.GetRequiredService<IPublishMatchdayScheduleService>();
            var simulateService = _provider.GetRequiredService<ISimulateMatchdayService>();

            var jornada = fixtureService.GerarJornada(numeroJornada);
            _contexto.Definir(jornada);

            await publishService.PublicarJornadaAsync(jornada, CancellationToken.None);
            _contexto.MarcarComoPublicada();

            await simulateService.SimularJornadaAsync(jornada, CancellationToken.None);
            _contexto.MarcarComoSimulada();

            Console.WriteLine($"Fluxo completo da jornada {numeroJornada} concluído com sucesso.");
        }

        private bool TryGetNumeroJornada(string[] args, out int numeroJornada)
        {
            numeroJornada = 0;

            if (args.Length < 2 || !int.TryParse(
                args[1], 
                out numeroJornada) || 
                numeroJornada < 1 || 
                numeroJornada > 34)
            {
                Console.WriteLine("Uso correto: <comando> <numeroJornada>");
                Console.WriteLine("Exemplo: fluxo 1");
                return false;
            }

            return true;
        }
    }
}
