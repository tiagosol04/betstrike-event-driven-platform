using System.Net.Http.Json;
using GeradorDadosFutebol.Application.Services.GenerateFixtureService;
using GeradorDadosFutebol.Application.Services.PublishMatchdayScheduleService;
using GeradorDadosFutebol.Application.Services.SimulateMatchdayService;
using GeradorDadosFutebol.Domain.Entities;
using GeradorDadosFutebol.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GeradorDadosFutebol.Web.Pages;

public class IndexModel : PageModel
{
    private readonly IGenerateFixtureService _generateFixtureService;
    private readonly IPublishMatchdayScheduleService _publishService;
    private readonly ISimulateMatchdayService _simulateService;
    private readonly JornadaAtualContexto _contexto;
    private readonly IHttpClientFactory _httpClientFactory;

    public IndexModel(
        IGenerateFixtureService generateFixtureService,
        IPublishMatchdayScheduleService publishService,
        ISimulateMatchdayService simulateService,
        JornadaAtualContexto contexto,
        IHttpClientFactory httpClientFactory)
    {
        _generateFixtureService = generateFixtureService;
        _publishService = publishService;
        _simulateService = simulateService;
        _contexto = contexto;
        _httpClientFactory = httpClientFactory;
    }

    [BindProperty]
    public int Ano { get; set; } = DateTime.UtcNow.Year;

    [BindProperty]
    public int NumeroJornada { get; set; } = 1;

    public JornadaAtualContexto Contexto => _contexto;

    public string? Mensagem { get; set; }
    public string MensagemTipo { get; set; } = "info";

    public void OnGet()
    {
        Mensagem = TempData["Mensagem"] as string;
        MensagemTipo = TempData["MensagemTipo"] as string ?? "info";

        // Restaurar o ano escolhido para a época não saltar para o ano atual após redirect
        if (_contexto.AnoJornada.HasValue)
            Ano = _contexto.AnoJornada.Value;
    }

    public void OnPostGerar()
    {
        var jornada = _generateFixtureService.GerarJornada(Ano, NumeroJornada);
        _contexto.Definir(jornada, Ano);
        Mensagem = $"Jornada {NumeroJornada} de {Ano} gerada com sucesso. Clique em \"Publicar Calendário\" para continuar.";
        MensagemTipo = "success";
    }

    public async Task<IActionResult> OnPostPublicarAsync()
    {
        if (_contexto.Jornada is null)
        {
            TempData["Mensagem"] = "Nenhuma jornada gerada. Gere uma jornada primeiro.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage();
        }

        try
        {
            await _publishService.PublicarJornadaAsync(_contexto.Jornada, CancellationToken.None);
            _contexto.MarcarComoPublicada();
            await SincronizarJogosComGestorAsync(_contexto.Jornada, CancellationToken.None);
            TempData["Mensagem"] = "Calendário publicado com sucesso. Pode agora clicar em \"Iniciar Simulação Live\".";
            TempData["MensagemTipo"] = "success";
        }
        catch (HttpRequestException ex) when (
            ex.Message.Contains("409", StringComparison.Ordinal) ||
            ex.Message.Contains("Conflict", StringComparison.OrdinalIgnoreCase) ||
            ex.Message.Contains("já existe", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Mensagem"] = "Esta jornada já existe na Plataforma de Resultados. Gere outra jornada (número ou ano diferente) ou limpe os dados antes de publicar novamente.";
            TempData["MensagemTipo"] = "error";
        }
        catch (InvalidOperationException ex) when (
            ex.Message.Contains("duplicados", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Mensagem"] = $"Jornada contém códigos duplicados: {ex.Message}";
            TempData["MensagemTipo"] = "error";
        }
        catch (Exception ex)
        {
            TempData["Mensagem"] = $"Erro ao publicar calendário: {ex.Message}";
            TempData["MensagemTipo"] = "error";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSimularAsync()
    {
        if (_contexto.Jornada is null)
        {
            TempData["Mensagem"] = "Nenhuma jornada gerada. Gere e publique uma jornada primeiro.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage();
        }

        if (_contexto.Estado != EstadoJornada.Publicada)
        {
            TempData["Mensagem"] = $"O calendário ainda não foi publicado (estado atual: {_contexto.Estado}). Clique em \"Publicar Calendário\" antes de iniciar a simulação.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage();
        }

        try
        {
            await _simulateService.SimularJornadaAsync(_contexto.Jornada, CancellationToken.None);
            _contexto.MarcarComoSimulada();
            TempData["Mensagem"] = "Simulação concluída com sucesso.";
            TempData["MensagemTipo"] = "success";
        }
        catch (Exception ex)
        {
            TempData["Mensagem"] = $"Erro durante a simulação: {ex.Message}";
            TempData["MensagemTipo"] = "error";
        }

        return RedirectToPage();
    }

    // "Preparar Demo" — apenas gera e publica (sem simular), para não bloquear a página
    public async Task<IActionResult> OnPostPrepararDemoAsync()
    {
        try
        {
            var jornada = _generateFixtureService.GerarJornada(Ano, NumeroJornada);
            _contexto.Definir(jornada, Ano);

            await _publishService.PublicarJornadaAsync(jornada, CancellationToken.None);
            _contexto.MarcarComoPublicada();
            await SincronizarJogosComGestorAsync(jornada, CancellationToken.None);

            TempData["Mensagem"] = "Demo preparada! Clique em \"Iniciar Simulação Live\" para arrancar os jogos.";
            TempData["MensagemTipo"] = "success";
        }
        catch (HttpRequestException ex) when (
            ex.Message.Contains("409", StringComparison.Ordinal) ||
            ex.Message.Contains("Conflict", StringComparison.OrdinalIgnoreCase) ||
            ex.Message.Contains("já existe", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Mensagem"] = "Esta jornada já existe na Plataforma de Resultados. Gere outra jornada (número ou ano diferente) ou limpe os dados.";
            TempData["MensagemTipo"] = "error";
        }
        catch (Exception ex)
        {
            TempData["Mensagem"] = $"Erro ao preparar demo: {ex.Message}";
            TempData["MensagemTipo"] = "error";
        }

        return RedirectToPage();
    }

    // Publica os jogos diretamente no gestor-apostas via HTTP.
    // O plataforma-resultados publica para Kafka mas o gestor-apostas escuta RabbitMQ —
    // esta chamada direta resolve o desalinhamento de transporte sem tocar na infraestrutura.
    // 409 Conflict é ignorado (jogo já existe); qualquer outro erro não bloqueia a publicação.
    private async Task SincronizarJogosComGestorAsync(Jornada jornada, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("BetStrikeApi");
        foreach (var jogo in jornada.Jogos)
        {
            try
            {
                var resp = await client.PostAsJsonAsync("api/jogos", new
                {
                    codigoJogo = jogo.Codigo,
                    dataHora   = jogo.Data.ToDateTime(jogo.HoraInicio),
                    equipaCasa = jogo.EquipaCasa.Nome,
                    equipaFora = jogo.EquipaFora.Nome,
                    competicao = "Primeira Liga"
                }, ct);

                if (!resp.IsSuccessStatusCode && resp.StatusCode != System.Net.HttpStatusCode.Conflict)
                {
                    var body = await resp.Content.ReadAsStringAsync(ct);
                    throw new HttpRequestException(
                        $"gestor-apostas rejeitou jogo {jogo.Codigo}: {(int)resp.StatusCode} {body}");
                }
            }
            catch (HttpRequestException ex) when (ex.Message.Contains("Conflict") || ex.Message.Contains("409"))
            {
                // jogo já existe — ignorar
            }
        }
    }
}
