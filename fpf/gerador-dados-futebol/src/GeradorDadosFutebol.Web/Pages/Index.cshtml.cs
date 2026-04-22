using GeradorDadosFutebol.Application;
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

    public void OnGet()
    {
        Mensagem = TempData["Mensagem"] as string;
    }

    public void OnPostGerar()
    {
        var jornada = _generateFixtureService.GerarJornada(Ano, NumeroJornada);
        _contexto.Definir(jornada);
        Mensagem = $"Jornada {NumeroJornada} de {Ano} gerada com sucesso.";
    }

    public async Task<IActionResult> OnPostPublicarAsync()
    {
        if (_contexto.Jornada is null)
        {
            TempData["Mensagem"] = "Nenhuma jornada gerada.";
            return RedirectToPage();
        }

        try
        {
            await _publishService.PublicarJornadaAsync(_contexto.Jornada, CancellationToken.None);
            _contexto.MarcarComoPublicada();
            TempData["Mensagem"] = "Jornada publicada com sucesso.";
        }
        catch (Exception ex)
        {
            TempData["Mensagem"] = $"Erro ao publicar jornada: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSimularAsync()
    {
        if (_contexto.Jornada is null || _contexto.Estado != EstadoJornada.Publicada)
        {
            TempData["Mensagem"] = "Jornada inválida para simulação.";
            return RedirectToPage();
        }

        try
        {
            await _simulateService.SimularJornadaAsync(_contexto.Jornada, CancellationToken.None);
            _contexto.MarcarComoSimulada();
            TempData["Mensagem"] = "Simulação concluída com sucesso.";
        }
        catch (Exception ex)
        {
            TempData["Mensagem"] = $"Erro ao simular jornada: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task OnPostFluxoCompletoAsync()
    {
        var jornada = _generateFixtureService.GerarJornada(Ano, NumeroJornada);
        _contexto.Definir(jornada);

        await _publishService.PublicarJornadaAsync(jornada, CancellationToken.None);
        _contexto.MarcarComoPublicada();

        await _simulateService.SimularJornadaAsync(jornada, CancellationToken.None);
        _contexto.MarcarComoSimulada();

        Mensagem = "Fluxo completo concluído.";
    }
}