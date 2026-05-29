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

    public IndexModel(
        IGenerateFixtureService generateFixtureService,
        IPublishMatchdayScheduleService publishService,
        ISimulateMatchdayService simulateService,
        JornadaAtualContexto contexto)
    {
        _generateFixtureService = generateFixtureService;
        _publishService = publishService;
        _simulateService = simulateService;
        _contexto = contexto;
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
    }

    public void OnPostGerar()
    {
        var jornada = _generateFixtureService.GerarJornada(Ano, NumeroJornada);
        _contexto.Definir(jornada);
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
            _contexto.Definir(jornada);

            await _publishService.PublicarJornadaAsync(jornada, CancellationToken.None);
            _contexto.MarcarComoPublicada();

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
}
