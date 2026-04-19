using GeradorDadosFutebol.Application.CurrentMatchdayStore;
using GeradorDadosFutebol.Application.Dtos;
using GeradorDadosFutebol.Application.Services.GenerateFixtureService;
using GeradorDadosFutebol.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Services.PublishMatchdayScheduleService
{
    public class PublishMatchdayScheduleService : IPublishMatchdayScheduleService
    {
        private readonly IResultadosApiClient _resultadosApiClient;

        public PublishMatchdayScheduleService(IResultadosApiClient resultadosApiClient)
        {
            _resultadosApiClient = resultadosApiClient;
        }

        public async Task PublicarJornadaAsync(Jornada jornada, CancellationToken cancellationToken)
        {
            foreach (var jogo in jornada.Jogos)
            {
                var request = new CreateGameRequestDto
                {
                    Codigo = jogo.Codigo,
                    Data = jogo.Data,
                    HoraInicio = jogo.HoraInicio,
                    EquipaCasa = jogo.EquipaCasa.Nome,
                    EquipaFora = jogo.EquipaFora.Nome,
                    GolosCasa = jogo.GolosCasa,
                    GolosFora = jogo.GolosFora,
                    Estado = (int)jogo.Estado
                };

                await _resultadosApiClient.CriarJogoAsync(request, cancellationToken);
            }
        }
    }
}
