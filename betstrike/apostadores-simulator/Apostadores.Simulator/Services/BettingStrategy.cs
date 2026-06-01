using Apostadores.Simulator.Models;
using Microsoft.Extensions.Options;

namespace Apostadores.Simulator.Services;

public sealed class BettingStrategy
{
    private readonly SimulatorOptions _options;

    public BettingStrategy(IOptions<SimulatorOptions> options)
    {
        _options = options.Value;
    }

    public JogoDto? EscolherJogo(IReadOnlyList<JogoDto> jogos)
    {
        var elegiveis = jogos
            .Where(j => j.Estado == 1 || (_options.AllowLiveBets && j.Estado == 2))
            .ToList();

        if (elegiveis.Count == 0)
        {
            return null;
        }

        var emCurso = elegiveis
            .Where(j => j.Estado == 2)
            .ToList();

        // Se houver jogos em curso, aumenta a probabilidade de apostar neles.
        if (emCurso.Count > 0 && Random.Shared.NextDouble() < 0.65)
        {
            return emCurso[Random.Shared.Next(emCurso.Count)];
        }

        return elegiveis[Random.Shared.Next(elegiveis.Count)];
    }

    public FakeUser EscolherUtilizador(IReadOnlyList<FakeUser> users)
    {
        var roll = Random.Shared.NextDouble();

        FakeUserProfile profile = roll switch
        {
            < 0.60 => FakeUserProfile.Casual,
            < 0.90 => FakeUserProfile.Regular,
            _ => FakeUserProfile.Agressivo
        };

        var filtered = users
            .Where(u => u.Profile == profile)
            .ToList();

        if (filtered.Count == 0)
        {
            return users[Random.Shared.Next(users.Count)];
        }

        return filtered[Random.Shared.Next(filtered.Count)];
    }

    public decimal EscolherValor(FakeUserProfile profile)
    {
        var value = profile switch
        {
            FakeUserProfile.Casual => Random.Shared.Next(1, 11),
            FakeUserProfile.Regular => Random.Shared.Next(5, 31),
            FakeUserProfile.Agressivo => Random.Shared.Next(20, 101),
            _ => Random.Shared.Next(
                (int)_options.MinStake,
                (int)_options.MaxStake + 1)
        };

        return Math.Clamp(
            value,
            _options.MinStake,
            _options.MaxStake);
    }

    public string EscolherTipoApostaComOdds(
        FakeUserProfile profile,
        OddsDto odds)
    {
        return profile switch
        {
            // Casual: tende a escolher o resultado mais provável, ou seja, a odd mais baixa.
            FakeUserProfile.Casual => EscolherMaisProvavel(odds),

            // Regular: comportamento misto.
            FakeUserProfile.Regular => EscolherMisto(odds),

            // Agressivo: tende a procurar maior retorno, ou seja, odd mais alta.
            FakeUserProfile.Agressivo => EscolherMaisArriscado(odds),

            _ => EscolherMaisProvavel(odds)
        };
    }

    public decimal ObterOdd(OddsDto odds, string tipoAposta)
    {
        return tipoAposta.ToUpperInvariant() switch
        {
            "1" => odds.OddCasa,
            "X" => odds.OddEmpate,
            "2" => odds.OddFora,
            _ => 0
        };
    }

    private static string EscolherMaisProvavel(OddsDto odds)
    {
        var opcoes = CriarOpcoesOdds(odds);

        return opcoes
            .OrderBy(o => o.Odd)
            .First()
            .Tipo;
    }

    private static string EscolherMaisArriscado(OddsDto odds)
    {
        var opcoes = CriarOpcoesOdds(odds);

        return opcoes
            .OrderByDescending(o => o.Odd)
            .First()
            .Tipo;
    }

    private static string EscolherMisto(OddsDto odds)
    {
        var roll = Random.Shared.NextDouble();

        if (roll < 0.50)
        {
            return EscolherMaisProvavel(odds);
        }

        if (roll < 0.75)
        {
            return "X";
        }

        return EscolherMaisArriscado(odds);
    }

    private static List<(string Tipo, decimal Odd)> CriarOpcoesOdds(OddsDto odds)
    {
        return new List<(string Tipo, decimal Odd)>
        {
            ("1", odds.OddCasa),
            ("X", odds.OddEmpate),
            ("2", odds.OddFora)
        };
    }

    public TimeSpan EscolherDelay()
    {
        var min = Math.Max(1, _options.MinDelaySeconds);
        var max = Math.Max(min, _options.MaxDelaySeconds);

        return TimeSpan.FromSeconds(Random.Shared.Next(min, max + 1));
    }
}