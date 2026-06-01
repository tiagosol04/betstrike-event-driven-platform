using System.Net;
using System.Net.Http.Json;
using Apostadores.Simulator.Models;
using Microsoft.Extensions.Options;

namespace Apostadores.Simulator.Services;

public sealed class GestorApostasClient
{
    private readonly HttpClient _httpClient;
    private readonly SimulatorOptions _options;
    private readonly ILogger<GestorApostasClient> _logger;

    public GestorApostasClient(
        HttpClient httpClient,
        IOptions<SimulatorOptions> options,
        ILogger<GestorApostasClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;

        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
    }

    public async Task<IReadOnlyList<JogoDto>> ObterJogosAsync(
        CancellationToken cancellationToken)
    {
        var response = await _httpClient.GetAsync(
            _options.Endpoints.Jogos,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Falha ao obter jogos. StatusCode={StatusCode}",
                response.StatusCode);

            return [];
        }

        var jogos = await response.Content.ReadFromJsonAsync<List<JogoDto>>(
            cancellationToken: cancellationToken);

        return jogos ?? [];
    }

    public async Task<IReadOnlyList<UtilizadorDto>> ObterUtilizadoresAsync(
        CancellationToken cancellationToken)
    {
        var response = await _httpClient.GetAsync(
            _options.Endpoints.Utilizadores,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Falha ao obter utilizadores. StatusCode={StatusCode}",
                response.StatusCode);

            return [];
        }

        var utilizadores = await response.Content.ReadFromJsonAsync<List<UtilizadorDto>>(
            cancellationToken: cancellationToken);

        return utilizadores ?? [];
    }

    public async Task<UtilizadorDto?> CriarUtilizadorAsync(
        CriarUtilizadorRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _httpClient.PostAsJsonAsync(
            _options.Endpoints.CriarUtilizador,
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            _logger.LogWarning(
                "Falha ao criar utilizador fake. StatusCode={StatusCode}, Body={Body}",
                response.StatusCode,
                body);

            return null;
        }

        try
        {
            return await response.Content.ReadFromJsonAsync<UtilizadorDto>(
                cancellationToken: cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> CriarApostaAsync(
        CriarApostaRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _httpClient.PostAsJsonAsync(
            _options.Endpoints.CriarAposta,
            request,
            cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            return true;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            _logger.LogWarning(
                "Aposta rejeitada pela API. StatusCode={StatusCode}, Body={Body}",
                response.StatusCode,
                body);

            return false;
        }

        _logger.LogError(
            "Erro ao criar aposta. StatusCode={StatusCode}, Body={Body}",
            response.StatusCode,
            body);

        return false;
    }

    public async Task<OddsDto?> ObterOddsAsync(
    string codigoJogo,
    CancellationToken cancellationToken)
    {
        var endpoint = _options.Endpoints.Odds
            .Replace("{codigoJogo}", Uri.EscapeDataString(codigoJogo));

        var response = await _httpClient.GetAsync(
            endpoint,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Falha ao obter odds do jogo {CodigoJogo}. StatusCode={StatusCode}",
                codigoJogo,
                response.StatusCode);

            return null;
        }

        return await response.Content.ReadFromJsonAsync<OddsDto>(
            cancellationToken: cancellationToken);
    }
}