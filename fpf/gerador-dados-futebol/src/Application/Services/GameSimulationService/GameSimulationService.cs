using GeradorDadosFutebol.Application.Dtos;
using GeradorDadosFutebol.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Services.GameSimulationService
{
    public class GameSimulationService : IGameSimulationService
    {
        private readonly IResultadosApiClient apiClient;
        private readonly Random random = new();

        public GameSimulationService(IResultadosApiClient apiClient)
        {
            apiClient = apiClient;
        }

        public async Task SimularAsync(Jogo jogo, CancellationToken cancellationToken)
        {
            Console.WriteLine($"Jogo {jogo.Codigo} vai começar.");

            jogo.Iniciar();
            await EnviarUpdate(jogo, cancellationToken);

            for (int minuto = 10; minuto <= 90; minuto += 10)
            {
                await Task.Delay(1000, cancellationToken);

                var houveAlteracao = false;

                if (random.NextDouble() < 0.15)
                {
                    jogo.MarcarGoloCasa();
                    houveAlteracao = true;
                }

                if (random.NextDouble() < 0.15)
                {
                    jogo.MarcarGoloFora();
                    houveAlteracao = true;
                }

                await EnviarUpdate(jogo, cancellationToken);
            }

            jogo.Finalizar();
            Console.WriteLine($"Jogo {jogo.Codigo} terminou em {jogo.GolosCasa}-{jogo.GolosFora}");
            await EnviarUpdate(jogo, cancellationToken);
        }

        private async Task EnviarUpdate(Jogo jogo, CancellationToken cancellationToken)
        {
            //var request = new UpdateGameRequestDto
            //{
            //    Estado = (int)jogo.Estado,
            //    GolosCasa = jogo.GolosCasa,
            //    GolosFora = jogo.GolosFora
            //};

            //await _apiClient.AtualizarJogoAsync(jogo.Codigo, request, cancellationToken);

            Console.WriteLine($"{jogo.Codigo} | " +
                $"Estado={(int)jogo.Estado} | " +
                $"{jogo.EquipaCasa.Nome} " +
                $"{jogo.GolosCasa}-{jogo.GolosFora} " +
                $"{jogo.EquipaFora.Nome}");
        }
    }
}
