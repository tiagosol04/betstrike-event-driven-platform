using Apostadores.Simulator.Models;
using Microsoft.Extensions.Options;

namespace Apostadores.Simulator.Services;

public sealed class FakeUserFactory
{
    private readonly SimulatorOptions _options;

    public FakeUserFactory(IOptions<SimulatorOptions> options)
    {
        _options = options.Value;
    }

    public IReadOnlyList<CriarUtilizadorRequest> CriarRequests()
    {
        var users = new List<CriarUtilizadorRequest>();
        var runId = DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        for (var i = 1; i <= _options.NumberOfFakeUsers; i++)
        {
            var profile = GetProfile(i);

            var saldoInicial = profile switch
            {
                FakeUserProfile.Casual => Random.Shared.Next(25, 101),
                FakeUserProfile.Regular => Random.Shared.Next(100, 501),
                FakeUserProfile.Agressivo => Random.Shared.Next(500, 1501),
                _ => 100
            };

            users.Add(new CriarUtilizadorRequest
            {
                Nome = $"bot_{profile.ToString().ToLowerInvariant()}_{runId}_{i:000}",
                Email = $"bot_{profile.ToString().ToLowerInvariant()}_{runId}_{i:000}@betstrike.local",
                SaldoInicial = saldoInicial
            });
        }

        return users;
    }

    public static FakeUserProfile GetProfile(int index)
    {
        var bucket = index % 10;

        return bucket switch
        {
            0 => FakeUserProfile.Agressivo,
            >= 1 and <= 3 => FakeUserProfile.Regular,
            _ => FakeUserProfile.Casual
        };
    }

    public static FakeUserProfile GetProfileFromName(string nome)
    {
        if (nome.Contains("agressivo", StringComparison.OrdinalIgnoreCase))
        {
            return FakeUserProfile.Agressivo;
        }

        if (nome.Contains("regular", StringComparison.OrdinalIgnoreCase))
        {
            return FakeUserProfile.Regular;
        }

        return FakeUserProfile.Casual;
    }
}