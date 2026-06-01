using GestorApostas.Application.IRepository;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GestorApostas.Application.Services.OddsService
{
    public class OddsService : IOddsService
    {
        private readonly IJogoRepository _jogoRepo;

        public OddsService(IJogoRepository jogoRepo)
        {
            _jogoRepo = jogoRepo;
        }

        public async Task<OddsCalculada?> ObterOddsAsync(string codigoJogo)
        {
            var jogo = await _jogoRepo.ObterPorCodigoAsync(codigoJogo);
            return jogo is null ? null : Calcular(jogo.CodigoJogo, jogo.EquipaCasa, jogo.EquipaFora);
        }

        public async Task<List<OddsCalculada>> ObterOddsLoteAsync(List<string> codigosJogo)
        {
            var result = new List<OddsCalculada>();
            foreach (var codigo in codigosJogo)
            {
                var jogo = await _jogoRepo.ObterPorCodigoAsync(codigo);
                if (jogo is not null)
                    result.Add(Calcular(jogo.CodigoJogo, jogo.EquipaCasa, jogo.EquipaFora));
            }
            return result;
        }

        private static OddsCalculada Calcular(string codigoJogo, string equipaCasa, string equipaFora)
        {
            var fortes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Benfica", "Porto", "Sporting" };
            var medios  = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Braga", "Vitória SC", "Boavista" };

            int c = fortes.Contains(equipaCasa) ? 3 : medios.Contains(equipaCasa) ? 2 : 1;
            int f = fortes.Contains(equipaFora)  ? 3 : medios.Contains(equipaFora)  ? 2 : 1;

            var (baseCasa, baseEmpate, baseFora) = (c - f) switch
            {
                >= 2 => (1.40m, 4.50m, 7.00m),
                1    => (1.75m, 3.80m, 4.50m),
                0    => (2.20m, 3.30m, 3.10m),
                -1   => (4.50m, 3.80m, 1.75m),
                _    => (7.00m, 4.50m, 1.40m)
            };

            // Seed determinístico: mesma chamada → mesmas odds
            unchecked
            {
                var seed = 0;
                foreach (var ch in codigoJogo)
                    seed = seed * 31 + ch;

                var rng = new Random(seed);

                decimal Vary(decimal odd) =>
                    Math.Max(1.01m, Math.Round(odd + (decimal)(rng.NextDouble() * 0.30 - 0.15), 2));

                return new OddsCalculada(codigoJogo, Vary(baseCasa), Vary(baseEmpate), Vary(baseFora));
            }
        }
    }
}
