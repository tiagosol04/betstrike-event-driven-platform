using GeradorDadosFutebol.Application.CurrentMatchdayStore;
using GeradorDadosFutebol.Application.Services.GameCodeGenerator;
using GeradorDadosFutebol.Application.Services.GenerateFixtureService;
using GeradorDadosFutebol.Domain.Entities;

namespace GeradorDadosFutebol.Application.Services.GenerateFixtureService;

public class GenerateFixtureService : IGenerateFixtureService
{
    private readonly IGameCodeGenerator gameCodeGenerator;

    public GenerateFixtureService(
        IGameCodeGenerator gameCodeGenerator)
    {
        this.gameCodeGenerator = gameCodeGenerator;
    }

    public Jornada GerarJornada(int ano, int numeroJornada)
    {
        if (ano < 2025)
            throw new ArgumentOutOfRangeException(
                nameof(ano),
                "Calma aí viajante do tempo — ainda não temos dados antes de 2025.");

        if (ano > 2100)
            throw new ArgumentOutOfRangeException(
                nameof(ano),
                "Isso já é futebol intergaláctico. Fica abaixo de 2100 por agora.");

        if (numeroJornada < 1 || numeroJornada > 34)
            throw new ArgumentOutOfRangeException(
                nameof(numeroJornada),
                "A jornada tem de estar entre 1 e 34.");

        var calendario = GerarCalendarioCompleto(ano);
        return calendario.Jornadas.Single(j => j.Numero == numeroJornada);
    }

    private Calendario GerarCalendarioCompleto(int ano)
    {
        var equipas = ObterEquipas();
        var random = new Random();
        equipas = equipas.OrderBy(_ => random.Next()).ToList();

        var primeiraVolta = GerarPrimeiraVolta(ano, equipas);
        var segundaVolta = GerarSegundaVolta(ano, primeiraVolta);

        var jornadas = primeiraVolta.Concat(segundaVolta).ToList();

        return new Calendario(jornadas);
    }

    private List<Jornada> GerarPrimeiraVolta(int ano, List<Equipa> equipas)
    {
        var jornadas = new List<Jornada>();
        var rotacao = new List<Equipa>(equipas);

        var dataBase = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        var horaBase = new TimeOnly(15, 0);

        for (int ronda = 0; ronda < 17; ronda++)
        {
            var jogos = new List<Jogo>();

            for (int i = 0; i < rotacao.Count / 2; i++)
            {
                var equipaCasa = rotacao[i];
                var equipaFora = rotacao[rotacao.Count - 1 - i];

                if (ronda % 2 == 1)
                {
                    (equipaCasa, equipaFora) = (equipaFora, equipaCasa);
                }

                var numeroJornada = ronda + 1;
                var numeroJogo = i + 1;
                var codigo = gameCodeGenerator.Gerar(ano, numeroJornada, numeroJogo);
                var horaJogo = horaBase.AddMinutes(i * 30);

                jogos.Add(new Jogo(
                    codigo,
                    numeroJornada,
                    dataBase.AddDays(ronda),
                    horaJogo,
                    equipaCasa,
                    equipaFora));
            }

            jornadas.Add(new Jornada(ronda + 1, jogos));
            RotacionarEquipas(rotacao);
        }

        return jornadas;
    }

    private List<Jornada> GerarSegundaVolta(int ano, List<Jornada> primeiraVolta)
    {
        var segundaVolta = new List<Jornada>();

        foreach (var jornadaPrimeiraVolta in primeiraVolta)
        {
            var numeroNovaJornada = jornadaPrimeiraVolta.Numero + 17;
            var jogos = new List<Jogo>();

            int numeroJogo = 1;

            foreach (var jogo in jornadaPrimeiraVolta.Jogos)
            {
                var codigo = gameCodeGenerator.Gerar(ano, numeroNovaJornada, numeroJogo);

                jogos.Add(new Jogo(
                    codigo,
                    numeroNovaJornada,
                    jogo.Data.AddDays(17),
                    jogo.HoraInicio,
                    jogo.EquipaFora,
                    jogo.EquipaCasa));

                numeroJogo++;
            }

            segundaVolta.Add(new Jornada(numeroNovaJornada, jogos));
        }

        return segundaVolta;
    }

    private void RotacionarEquipas(List<Equipa> equipas)
    {
        var fixa = equipas[0];
        var restantes = equipas.Skip(1).ToList();

        var ultima = restantes[^1];
        restantes.RemoveAt(restantes.Count - 1);
        restantes.Insert(0, ultima);

        equipas.Clear();
        equipas.Add(fixa);
        equipas.AddRange(restantes);
    }

    private List<Equipa> ObterEquipas()
    {
        return new List<Equipa>
        {
            new(1, "Benfica"),
            new(2, "Porto"),
            new(3, "Sporting"),
            new(4, "Braga"),
            new(5, "Vitória SC"),
            new(6, "Boavista"),
            new(7, "Famalicão"),
            new(8, "Moreirense"),
            new(9, "Gil Vicente"),
            new(10, "Casa Pia"),
            new(11, "Estoril"),
            new(12, "Arouca"),
            new(13, "Rio Ave"),
            new(14, "Farense"),
            new(15, "Nacional"),
            new(16, "Santa Clara"),
            new(17, "Estrela Amadora"),
            new(18, "AVS")
        };
    }
}