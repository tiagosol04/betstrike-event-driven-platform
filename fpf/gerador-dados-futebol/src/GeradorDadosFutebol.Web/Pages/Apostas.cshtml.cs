using System.Globalization;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GeradorDadosFutebol.Web.Pages;

// ── View models ──────────────────────────────────────────────────────────────

public class JogoVm
{
    public int      Id               { get; init; }
    public string   CodigoJogo       { get; init; } = "";
    public DateTime DataHora         { get; init; }
    public string   EquipaCasa       { get; init; } = "";
    public string   EquipaFora       { get; init; } = "";
    public string   Competicao       { get; init; } = "";
    public int      Estado           { get; init; }
    public string   EstadoDescricao  { get; init; } = "";
    public int?     GolosCasa        { get; init; }
    public int?     GolosFora        { get; init; }
    public int?     Minuto           { get; init; }
}

public class UtilizadorVm
{
    public int      Id          { get; init; }
    public string   Nome        { get; init; } = "";
    public string   Email       { get; init; } = "";
    public decimal? SaldoAtual  { get; init; }
}

public class ApostaVm
{
    public int      Id                    { get; init; }
    public string?  CodigoJogo            { get; init; }
    public string   TipoAposta            { get; init; } = "";
    public decimal  ValorApostado         { get; init; }
    public decimal  OddMomento            { get; init; }
    public int      EstadoAposta          { get; init; }
    public string   EstadoApostaDescricao { get; init; } = "";
    public DateTime DataHora              { get; init; }
    public decimal  PremioPotencial       { get; init; }
}

public class OddsJogo
{
    public decimal Odd1 { get; init; }
    public decimal OddX { get; init; }
    public decimal Odd2 { get; init; }
}

public class CriadoVm
{
    public int    Id       { get; init; }
    public string Mensagem { get; init; } = "";
}

// ── Page model ───────────────────────────────────────────────────────────────

public class ApostasModel : PageModel
{
    private readonly IHttpClientFactory _http;

    public ApostasModel(IHttpClientFactory http) => _http = http;

    // ── Bound properties ─────────────────────────────────────────────────────

    [BindProperty(SupportsGet = true)]
    public int UtilizadorId { get; set; } = 1;

    [BindProperty] public string  CodigoJogo           { get; set; } = "";
    [BindProperty] public string  TipoAposta           { get; set; } = "";
    [BindProperty] public decimal ValorApostado        { get; set; }
    [BindProperty] public decimal OddMomento           { get; set; }
    [BindProperty] public decimal ValorDeposito        { get; set; }
    [BindProperty] public string  NomeNovoUtilizador   { get; set; } = "";
    [BindProperty] public string  EmailNovoUtilizador  { get; set; } = "";

    // ── Page state ────────────────────────────────────────────────────────────

    public List<JogoVm>                    Jogos          { get; private set; } = new();
    public UtilizadorVm?                   Utilizador     { get; private set; }
    public List<ApostaVm>                  UltimasApostas { get; private set; } = new();
    public Dictionary<string, OddsJogo>   OddsPorJogo    { get; private set; } = new();
    public bool   ApiDisponivel { get; private set; } = true;
    public string? Mensagem     { get; private set; }
    public string  MensagemTipo { get; private set; } = "info";

    // ── GET ───────────────────────────────────────────────────────────────────

    public async Task OnGetAsync()
    {
        Mensagem     = TempData["Mensagem"]     as string;
        MensagemTipo = TempData["MensagemTipo"] as string ?? "info";
        await CarregarDadosAsync();
    }

    // ── POST: registar aposta ─────────────────────────────────────────────────

    public async Task<IActionResult> OnPostApostarAsync()
    {
        var client = _http.CreateClient("BetStrikeApi");
        try
        {
            var resp = await client.PostAsJsonAsync("api/apostas", new
            {
                codigoJogo    = CodigoJogo,
                utilizadorId  = UtilizadorId,
                tipoAposta    = TipoAposta,
                valorApostado = ValorApostado,
                oddMomento    = OddMomento
            });

            if (resp.IsSuccessStatusCode)
            {
                var premio = (ValorApostado * OddMomento).ToString("F2", CultureInfo.InvariantCulture);
                TempData["Mensagem"]     = $"Aposta registada! Prémio potencial: {premio}€";
                TempData["MensagemTipo"] = "success";
            }
            else
            {
                TempData["Mensagem"]     = $"Não foi possível registar a aposta (HTTP {(int)resp.StatusCode}).";
                TempData["MensagemTipo"] = "error";
            }
        }
        catch
        {
            TempData["Mensagem"]     = "Serviço de apostas indisponível. Verifique se o gestor-apostas está em execução.";
            TempData["MensagemTipo"] = "error";
        }

        return RedirectToPage(new { utilizadorId = UtilizadorId });
    }

    // ── POST: depositar ───────────────────────────────────────────────────────

    public async Task<IActionResult> OnPostDepositarAsync()
    {
        var client = _http.CreateClient("BetStrikeApi");
        try
        {
            var resp = await client.PostAsJsonAsync("api/pagamentos/deposito", new
            {
                utilizadorId = UtilizadorId,
                valor        = ValorDeposito
            });

            TempData["Mensagem"]     = resp.IsSuccessStatusCode
                ? $"Depósito de {ValorDeposito.ToString("F2", CultureInfo.InvariantCulture)}€ efetuado com sucesso!"
                : "Erro ao efetuar depósito.";
            TempData["MensagemTipo"] = resp.IsSuccessStatusCode ? "success" : "error";
        }
        catch
        {
            TempData["Mensagem"]     = "Serviço de pagamentos indisponível.";
            TempData["MensagemTipo"] = "error";
        }

        return RedirectToPage(new { utilizadorId = UtilizadorId });
    }

    // ── POST: criar utilizador ────────────────────────────────────────────────

    public async Task<IActionResult> OnPostCriarUtilizadorAsync()
    {
        var client = _http.CreateClient("BetStrikeApi");
        try
        {
            var resp = await client.PostAsJsonAsync("api/utilizadores", new
            {
                nome  = NomeNovoUtilizador,
                email = EmailNovoUtilizador
            });

            if (resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadFromJsonAsync<CriadoVm>();
                TempData["Mensagem"]     = $"Utilizador criado com sucesso! ID: {body?.Id} · Saldo inicial: 50.00€";
                TempData["MensagemTipo"] = "success";
                return RedirectToPage(new { utilizadorId = body?.Id ?? 1 });
            }

            TempData["Mensagem"]     = "Erro ao criar utilizador (e-mail já registado ou dados inválidos).";
            TempData["MensagemTipo"] = "error";
        }
        catch
        {
            TempData["Mensagem"]     = "Serviço indisponível.";
            TempData["MensagemTipo"] = "error";
        }

        return RedirectToPage(new { utilizadorId = UtilizadorId });
    }

    // ── Carregamento de dados ─────────────────────────────────────────────────

    private async Task CarregarDadosAsync()
    {
        var client = _http.CreateClient("BetStrikeApi");
        try
        {
            var tVivos  = client.GetFromJsonAsync<List<JogoVm>>("api/jogos?estado=2");
            var tAgend  = client.GetFromJsonAsync<List<JogoVm>>("api/jogos?estado=1");
            var tApost  = client.GetFromJsonAsync<List<ApostaVm>>($"api/apostas?utilizadorId={UtilizadorId}");
            var respUser = client.GetAsync($"api/utilizadores/{UtilizadorId}");

            await Task.WhenAll(tVivos, tAgend, tApost, respUser);

            var vivos = await tVivos ?? new();
            var agend = await tAgend ?? new();
            Jogos = vivos.Concat(agend).ToList();

            var ru = await respUser;
            if (ru.IsSuccessStatusCode)
                Utilizador = await ru.Content.ReadFromJsonAsync<UtilizadorVm>();

            var todasApostas = await tApost ?? new();
            UltimasApostas  = todasApostas
                .OrderByDescending(a => a.DataHora)
                .Take(6)
                .ToList();

            OddsPorJogo = GerarOdds(Jogos);
        }
        catch
        {
            ApiDisponivel = false;
        }
    }

    // ── Geração de odds (modelo estático por força relativa) ──────────────────

    private static Dictionary<string, OddsJogo> GerarOdds(List<JogoVm> jogos)
    {
        var fortes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "Benfica", "Porto", "Sporting" };
        var medios = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "Braga", "Vitória SC", "Boavista" };

        return jogos.ToDictionary(
            j => j.CodigoJogo,
            j =>
            {
                int c = fortes.Contains(j.EquipaCasa) ? 3 : medios.Contains(j.EquipaCasa) ? 2 : 1;
                int f = fortes.Contains(j.EquipaFora) ? 3 : medios.Contains(j.EquipaFora) ? 2 : 1;
                return (c - f) switch
                {
                    >= 2 => new OddsJogo { Odd1 = 1.40m, OddX = 4.50m, Odd2 = 7.00m },
                    1    => new OddsJogo { Odd1 = 1.75m, OddX = 3.80m, Odd2 = 4.50m },
                    0    => new OddsJogo { Odd1 = 2.20m, OddX = 3.30m, Odd2 = 3.10m },
                    -1   => new OddsJogo { Odd1 = 4.50m, OddX = 3.80m, Odd2 = 1.75m },
                    _    => new OddsJogo { Odd1 = 7.00m, OddX = 4.50m, Odd2 = 1.40m }
                };
            });
    }
}
