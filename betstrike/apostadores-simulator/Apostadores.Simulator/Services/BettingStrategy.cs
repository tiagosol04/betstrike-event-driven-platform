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

        // Mais realista: se houver jogos em curso, há maior probabilidade de apostar neles.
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

    public string EscolherTipoAposta(FakeUserProfile profile)
    {
        var roll = Random.Shared.NextDouble();

        return profile switch
        {
            FakeUserProfile.Casual => roll switch
            {
                < 0.50 => "1",
                < 0.75 => "X",
                _ => "2"
            },

            FakeUserProfile.Regular => roll switch
            {
                < 0.45 => "1",
                < 0.70 => "X",
                _ => "2"
            },

            FakeUserProfile.Agressivo => roll switch
            {
                < 0.35 => "1",
                < 0.50 => "X",
                _ => "2"
            },

            _ => "1"
        };
    }

    public decimal EscolherOdd(
    string tipoAposta,
    FakeUserProfile profile)
    {
        var odd = tipoAposta switch
        {
            "1" => RandomDecimal(1.35m, 2.40m),
            "X" => RandomDecimal(2.80m, 4.20m),
            "2" => RandomDecimal(1.80m, 4.00m),
            _ => RandomDecimal(1.50m, 3.00m)
        };

        // Apostadores agressivos tendem a aceitar odds mais altas.
        if (profile == FakeUserProfile.Agressivo)
        {
            odd += RandomDecimal(0.20m, 0.80m);
        }

        return Math.Round(odd, 2);
    }

    private static decimal RandomDecimal(decimal min, decimal max)
    {
        var value = (decimal)Random.Shared.NextDouble();

        return min + value * (max - min);
    }

    public TimeSpan EscolherDelay()
    {
        var min = Math.Max(1, _options.MinDelaySeconds);
        var max = Math.Max(min, _options.MaxDelaySeconds);

        return TimeSpan.FromSeconds(Random.Shared.Next(min, max + 1));
    }
}