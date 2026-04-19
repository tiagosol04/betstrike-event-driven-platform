using GeradorDadosFutebol.Application.Dtos;
using GeradorDadosFutebol.Application.Services;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace GeradorDadosFutebol.Infrastructure.Client
{
    public class ResultadosApiClient : IResultadosApiClient
    {
        private readonly HttpClient httpClient;
        private readonly ILogger<ResultadosApiClient> logger;

        public ResultadosApiClient(
            HttpClient httpClient, 
            ILogger<ResultadosApiClient> logger)
        {
            this.httpClient = httpClient;
            this.logger = logger;
        }

        public async Task CriarJogoAsync(
            CreateGameRequestDto request, 
            CancellationToken cancellationToken)
        {
            logger.LogInformation(
                "[POST] Criar jogo {Codigo} | {Casa} vs {Fora}",
                request.Codigo,
                request.EquipaCasa,
                request.EquipaFora);

            var response = await httpClient
                .PostAsJsonAsync("api/jogos", request, cancellationToken);

            response.EnsureSuccessStatusCode();
        }

        public async Task AtualizarJogoAsync(
            string codigoJogo, 
            UpdateGameRequestDto request, 
            CancellationToken cancellationToken)
        {
            logger.LogInformation(
                "[PUT] Update {Codigo} | Estado={Estado} | {Casa}-{Fora}",
                codigoJogo,
                request.Estado,
                request.GolosCasa,
                request.GolosFora);

            var response = await httpClient
                .PutAsJsonAsync($"api/jogos/{codigoJogo}", request, cancellationToken);

            response.EnsureSuccessStatusCode();
        }
    }
}