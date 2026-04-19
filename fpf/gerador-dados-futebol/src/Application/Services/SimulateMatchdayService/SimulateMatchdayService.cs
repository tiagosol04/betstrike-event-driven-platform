using GeradorDadosFutebol.Application.CurrentMatchdayStore;
using GeradorDadosFutebol.Application.Services.GameSimulationService;
using GeradorDadosFutebol.Application.Services.GenerateFixtureService;
using GeradorDadosFutebol.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Services.SimulateMatchdayService
{
    public class SimulateMatchdayService : ISimulateMatchdayService
    {
        private readonly IGameSimulationService _gameSimulationService;

        public SimulateMatchdayService(IGameSimulationService gameSimulationService)
        {
            _gameSimulationService = gameSimulationService;
        }

        public async Task SimularJornadaAsync(Jornada jornada, CancellationToken cancellationToken)
        {
            var tasks = jornada.Jogos
                .Select(jogo => _gameSimulationService.SimularAsync(jogo, cancellationToken));

            await Task.WhenAll(tasks);
        }
    }
}
