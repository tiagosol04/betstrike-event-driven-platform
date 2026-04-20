using GeradorDadosFutebol.Application.Dtos;
using GeradorDadosFutebol.Domain.Entities;

namespace GeradorDadosFutebol.Application.Services.GameSimulationService;

public class GameSimulationService : IGameSimulationService
{
    private readonly IResultadosApiClient _apiClient;
    private readonly JornadaAtualContexto _contexto;
    private readonly Random _random = new();

    public GameSimulationService(
        IResultadosApiClient apiClient, 
        JornadaAtualContexto contexto)
    {
        _apiClient = apiClient;
        _contexto = contexto;
    }

    public async Task SimularAsync(Jogo jogo, CancellationToken cancellationToken)
    {
        Console.WriteLine($"\n🏁 Jogo {jogo.Codigo} vai começar.");
        Console.WriteLine($"{jogo.EquipaCasa.Nome} vs {jogo.EquipaFora.Nome}\n");

        jogo.Iniciar();
        await EnviarUpdate(jogo, cancellationToken);

        for (int minuto = 10; minuto <= 90; minuto += 10)
        {
            _contexto.AtualizarMinuto(minuto);

            await Task.Delay(10000, cancellationToken);

            var houveGolo = false;

            if (_random.NextDouble() < 0.15)
            {
                jogo.MarcarGoloCasa();
                Console.WriteLine($"⚽ GOLO! {jogo.EquipaCasa.Nome}");
                houveGolo = true;
            }

            if (_random.NextDouble() < 0.15)
            {
                jogo.MarcarGoloFora();
                Console.WriteLine($"⚽ GOLO! {jogo.EquipaFora.Nome}");
                houveGolo = true;
            }

            if (!houveGolo)
            {
                Console.WriteLine("… sem alterações");
            }

            await EnviarUpdate(jogo, cancellationToken);
        }

        jogo.Finalizar();

        Console.WriteLine($"\n🔚 FIM DO JOGO");
        Console.WriteLine($"{jogo.EquipaCasa.Nome} {jogo.GolosCasa}-{jogo.GolosFora} {jogo.EquipaFora.Nome}\n");

        await EnviarUpdate(jogo, cancellationToken);
    }

    private async Task EnviarUpdate(Jogo jogo, CancellationToken cancellationToken)
    {
        var request = new UpdateGameRequestDto
        {
            Estado = (int)jogo.Estado,
            GolosCasa = jogo.GolosCasa,
            GolosFora = jogo.GolosFora
        };

        await _apiClient.AtualizarJogoAsync(jogo.Codigo, request, cancellationToken);

        Console.WriteLine(
            $"{jogo.Codigo} | Estado={(int)jogo.Estado} | " +
            $"{jogo.EquipaCasa.Nome} {jogo.GolosCasa}-{jogo.GolosFora} {jogo.EquipaFora.Nome}"
        );
    }
}