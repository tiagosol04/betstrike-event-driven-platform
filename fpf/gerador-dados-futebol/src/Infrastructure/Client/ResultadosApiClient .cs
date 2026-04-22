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
            var response = await httpClient.PostAsJsonAsync("api/jogos", request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);

                logger.LogError(
                    "Erro ao criar jogo. Status={Status}. Codigo={Codigo}. Casa={Casa}. Fora={Fora}. Data={Data}. Hora={Hora}. Body={Body}",
                    (int)response.StatusCode,
                    request.Codigo,
                    request.EquipaCasa,
                    request.EquipaFora,
                    request.Data,
                    request.HoraInicio,
                    body);

                throw new HttpRequestException(
                    $"Erro ao criar jogo {request.Codigo}: {(int)response.StatusCode} {response.ReasonPhrase}. Body: {body}");
            }
        }

        public async Task AtualizarJogoAsync(
            string codigoJogo, 
            UpdateGameRequestDto request, 
            CancellationToken cancellationToken)
        {

            var response = await httpClient
                .PutAsJsonAsync($"api/jogos/{codigoJogo}", request, cancellationToken);

            response.EnsureSuccessStatusCode();
        }
    }
}