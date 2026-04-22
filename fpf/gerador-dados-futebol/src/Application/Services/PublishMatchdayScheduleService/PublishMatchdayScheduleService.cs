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
            var codigosDuplicados = jornada.Jogos
                .GroupBy(j => j.Codigo)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (codigosDuplicados.Any())
            {
                throw new InvalidOperationException(
                    $"Existem códigos duplicados na jornada: {string.Join(", ", codigosDuplicados)}");
            }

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
