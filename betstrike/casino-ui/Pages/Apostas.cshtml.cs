using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BetStrike.CasinoUi.Pages;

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

// DTO de deserialização da resposta do endpoint /api/odds/lote
public class OddsApiVm
{
    public string  CodigoJogo { get; init; } = "";
    public decimal OddCasa    { get; init; }
    public decimal OddEmpate  { get; init; }
    public decimal OddFora    { get; init; }
}

public class CriadoVm
{
    public int    Id       { get; init; }
    public string Mensagem { get; init; } = "";
}

public class JornadaHubVm
{
    public int?     Numero              { get; init; }
    public int?     Ano                 { get; init; }
    public string   Epoca               { get; init; } = "";
    public string   EstadoDescricao     { get; init; } = "";
    public string   EstadoClasse        { get; init; } = "";
    public int      TotalJogos          { get; init; }
    public int      JogosVivos          { get; init; }
    public int      JogosAgendados      { get; init; }
    public int      JogosFinalizados    { get; init; }
    public int      JogosCancelados     { get; init; }
    public DateTime UltimaSincronizacao { get; init; }
    public bool     ApostasDisponiveis  { get; init; }
}

public class SimuladorResultadoVm
{
    public int          TotalTentadas            { get; init; }
    public int          TotalCriadas             { get; init; }
    public int          TotalFalhadas            { get; init; }
    public int          FalhadasPorSaldo         { get; init; }
    public decimal      MontanteTotalApostado    { get; init; }
    public decimal      RetornoPotencialAgregado { get; init; }
    public decimal?     SaldoAntes               { get; init; }
    public decimal?     SaldoDepois              { get; init; }
    public decimal      TotalDebitado            { get; init; }
    public int          UtilizadoresEnvolvidos   { get; init; }
    public long         DuracaoMs                { get; init; }
    public List<string> Erros                    { get; init; } = new();
}

public record JornadaChave(int Ano, int Numero);

// DTOs de deserialização da API /api/multiplas
public class MultiplaApiVm
{
    public int      Id              { get; init; }
    public decimal  ValorApostado   { get; init; }
    public decimal  OddCombinada    { get; init; }
    public decimal  PremioPotencial { get; init; }
    public int      Estado          { get; init; }
    public string   EstadoDescricao { get; init; } = "";
    public DateTime DataHora        { get; init; }
    public List<MultiplaSelecaoApiVm> Selecoes { get; init; } = new();
}
public class MultiplaSelecaoApiVm
{
    public string  CodigoJogo         { get; init; } = "";
    public string  TipoAposta         { get; init; } = "";
    public decimal OddMomento         { get; init; }
    public int?    Resultado          { get; init; }
    public string  ResultadoDescricao { get; init; } = "";
}

public class MultiplaSelecaoVm
{
    public string  CodigoJogo          { get; init; } = "";
    public string  TipoAposta          { get; init; } = "";
    public decimal OddMomento          { get; init; }
    public int?    Resultado           { get; init; }
    public string  ResultadoDescricao  { get; init; } = "";
}

public class MultiplaVm
{
    public int      Id              { get; init; }
    public decimal  ValorApostado   { get; init; }
    public decimal  OddCombinada    { get; init; }
    public decimal  PremioPotencial { get; init; }
    public int      Estado          { get; init; }
    public string   EstadoDescricao { get; init; } = "";
    public DateTime DataHora        { get; init; }
    public List<MultiplaSelecaoVm> Selecoes { get; init; } = new();
}

// ── Page model ───────────────────────────────────────────────────────────────

public class ApostasModel : PageModel
{
    private readonly IHttpClientFactory _http;

    public ApostasModel(IHttpClientFactory http)
    {
        _http = http;
    }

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

    // Centro de Controlo — cancelar jogo
    [BindProperty] public string CodigoJogoCancelar { get; set; } = "";

    // Centro de Controlo — simulador
    [BindProperty] public int     NumApostas       { get; set; } = 25;
    [BindProperty] public int     NumUtilizadores  { get; set; } = 5;
    [BindProperty] public decimal ValorMin         { get; set; } = 1m;
    [BindProperty] public decimal ValorMax         { get; set; } = 10m;
    [BindProperty] public string  ModoDistribuicao { get; set; } = "equilibrado";

    // Jornada ativa — detetada automaticamente; não exposta via URL
    public int? Jornada { get; private set; }
    public int? Ano     { get; private set; }

    // ── Page state ────────────────────────────────────────────────────────────

    public List<JogoVm>                  Jogos              { get; private set; } = new();
    public List<JogoVm>                  JogosAll           { get; private set; } = new();
    public UtilizadorVm?                 Utilizador         { get; private set; }
    public List<ApostaVm>                UltimasApostas     { get; private set; } = new();
    public List<MultiplaVm>              UltimasMultiplas   { get; private set; } = new();
    public Dictionary<string, OddsJogo> OddsPorJogo        { get; private set; } = new();
    public JornadaHubVm?                 JornadaHub         { get; private set; }
    public SimuladorResultadoVm?         ResultadoSimulador { get; private set; }
    public bool   ApiDisponivel  { get; private set; } = true;
    public string? Mensagem      { get; private set; }
    public string  MensagemTipo  { get; private set; } = "info";
    public string? AvisoOdds     { get; private set; }

    // ── GET ───────────────────────────────────────────────────────────────────

    public async Task OnGetAsync()
    {
        Mensagem     = TempData["Mensagem"]     as string;
        MensagemTipo = TempData["MensagemTipo"] as string ?? "info";

        if (TempData["SimuladorResultado"] is string simJson)
        {
            try
            {
                ResultadoSimulador = JsonSerializer.Deserialize<SimuladorResultadoVm>(
                    simJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { /* ignora json inválido */ }
        }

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
                var body = await resp.Content.ReadAsStringAsync();
                var detalhe = TryExtrairMensagemErro(body);
                TempData["Mensagem"]     = detalhe ?? $"Aposta rejeitada (HTTP {(int)resp.StatusCode}).";
                TempData["MensagemTipo"] = "error";
            }
        }
        catch (TaskCanceledException)
        {
            TempData["Mensagem"]     = "Tempo limite excedido. O serviço de apostas demorou demasiado a responder — tente novamente.";
            TempData["MensagemTipo"] = "error";
        }
        catch (HttpRequestException ex)
        {
            TempData["Mensagem"]     = $"Serviço de apostas indisponível: {ex.Message}";
            TempData["MensagemTipo"] = "error";
        }

        return RedirectToPage(new { utilizadorId = UtilizadorId });
    }

    // ── POST: registar múltipla ───────────────────────────────────────────────────

    public async Task<IActionResult> OnPostMultiplaAsync(
        [FromForm] string selecoes,           // JSON das selecções enviado pelo JS
        [FromForm] decimal valorMultipla)
    {
        if (string.IsNullOrWhiteSpace(selecoes) || valorMultipla <= 0)
        {
            TempData["Mensagem"]     = "Dados inválidos para a múltipla.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId });
        }

        List<object>? picks;
        try
        {
            picks = System.Text.Json.JsonSerializer.Deserialize<List<System.Text.Json.JsonElement>>(selecoes)
                ?.Select(e => (object)new
                {
                    codigoJogo = e.GetProperty("jogo").GetString(),
                    tipoAposta = e.GetProperty("tipo").GetString(),
                    oddMomento = e.GetProperty("odd").GetDecimal()
                }).ToList();
        }
        catch
        {
            TempData["Mensagem"]     = "Formato inválido das selecções da múltipla.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId });
        }

        if (picks == null || picks.Count < 2)
        {
            TempData["Mensagem"]     = "Uma múltipla requer no mínimo 2 selecções.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId });
        }

        var client = _http.CreateClient("BetStrikeApi");
        try
        {
            var payload = new
            {
                utilizadorId  = UtilizadorId,
                valorApostado = valorMultipla,
                selecoes      = picks
            };
            var resp = await client.PostAsJsonAsync("api/multiplas", payload);

            if (resp.IsSuccessStatusCode)
            {
                var body    = await resp.Content.ReadAsStringAsync();
                var detalhe = TryExtrairMensagemErro(body);
                TempData["Mensagem"]     = detalhe ?? "Múltipla registada com sucesso!";
                TempData["MensagemTipo"] = "success";
            }
            else
            {
                var body    = await resp.Content.ReadAsStringAsync();
                var detalhe = TryExtrairMensagemErro(body);
                TempData["Mensagem"]     = detalhe ?? $"Múltipla rejeitada (HTTP {(int)resp.StatusCode}).";
                TempData["MensagemTipo"] = "error";
            }
        }
        catch (TaskCanceledException)
        {
            TempData["Mensagem"]     = "Tempo limite excedido. Tente novamente.";
            TempData["MensagemTipo"] = "error";
        }
        catch (HttpRequestException ex)
        {
            TempData["Mensagem"]     = $"Serviço de apostas indisponível: {ex.Message}";
            TempData["MensagemTipo"] = "error";
        }

        return RedirectToPage(new { utilizadorId = UtilizadorId });
    }

    private static string? TryExtrairMensagemErro(string body)
    {
        try
        {
            var doc = System.Text.Json.JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("mensagem", out var m)) return m.GetString();
            if (doc.RootElement.TryGetProperty("message",  out var m2)) return m2.GetString();
            if (doc.RootElement.TryGetProperty("detail",   out var m3)) return m3.GetString();
        }
        catch { /* body não é JSON válido */ }
        return null;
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

    // ── POST: cancelar jogo ───────────────────────────────────────────────────

    public async Task<IActionResult> OnPostCancelarJogoAsync()
    {
        if (string.IsNullOrWhiteSpace(CodigoJogoCancelar))
        {
            TempData["Mensagem"]     = "Selecione um jogo para cancelar.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId });
        }

        var client = _http.CreateClient("BetStrikeApi");
        try
        {
            var resp = await client.PutAsJsonAsync(
                $"api/jogos/{Uri.EscapeDataString(CodigoJogoCancelar)}",
                new { estado = 4, golosCasa = (int?)null, golosFora = (int?)null });

            TempData["Mensagem"] = resp.IsSuccessStatusCode
                ? $"Jogo {CodigoJogoCancelar} cancelado. Apostas pendentes anuladas e saldo reembolsado automaticamente."
                : $"Não foi possível cancelar o jogo (HTTP {(int)resp.StatusCode}).";
            TempData["MensagemTipo"] = resp.IsSuccessStatusCode ? "success" : "error";
        }
        catch
        {
            TempData["Mensagem"]     = "Serviço de apostas indisponível.";
            TempData["MensagemTipo"] = "error";
        }

        return RedirectToPage(new { utilizadorId = UtilizadorId });
    }

    // ── POST: simulador de afluência ──────────────────────────────────────────

    public async Task<IActionResult> OnPostSimularAfluenciaAsync()
    {
        var sw = Stopwatch.StartNew();
        var client = _http.CreateClient("BetStrikeApi");

        var numApostas = Math.Clamp(NumApostas, 1, 100);
        var vMin       = Math.Max(0.50m, ValorMin);
        var vMax       = Math.Clamp(ValorMax, vMin + 0.50m, 100m);

        // Carregar jogos elegíveis (estado 1=Agendado ou 2=EmCurso)
        List<JogoVm> jogosElegiveis;
        try
        {
            var todos = await client.GetFromJsonAsync<List<JogoVm>>("api/jogos") ?? new();
            var jornadaSimulador = DetectarJornadaAtiva(todos);
            jogosElegiveis = todos.Where(j => j.Estado is 1 or 2).ToList();

            // Restringir à jornada ativa
            if (jornadaSimulador != null)
                jogosElegiveis = jogosElegiveis
                    .Where(j => { var k = GetJornadaChave(j.CodigoJogo); return k?.Ano == jornadaSimulador.Ano && k?.Numero == jornadaSimulador.Numero; })
                    .ToList();
        }
        catch
        {
            TempData["Mensagem"]     = "Serviço de apostas indisponível.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId });
        }

        if (!jogosElegiveis.Any())
        {
            TempData["Mensagem"]     = "Não há jogos disponíveis para o simulador na jornada ativa. Gere e publique uma jornada primeiro.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId });
        }

        // Obter saldo inicial do utilizador
        decimal? saldoAntes = null;
        try
        {
            var ruAntes = await client.GetAsync($"api/utilizadores/{UtilizadorId}");
            if (ruAntes.IsSuccessStatusCode)
                saldoAntes = (await ruAntes.Content.ReadFromJsonAsync<UtilizadorVm>())?.SaldoAtual;
        }
        catch { /* continua sem saldo inicial */ }

        if (saldoAntes == null)
        {
            TempData["Mensagem"]     = "Não foi possível obter o saldo do utilizador.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId });
        }

        if (saldoAntes < vMin)
        {
            TempData["Mensagem"]     = $"Saldo insuficiente para executar o simulador ({saldoAntes.Value.ToString("F2", CultureInfo.InvariantCulture)}€). Deposite saldo ou reduza o valor mínimo ({vMin.ToString("F2", CultureInfo.InvariantCulture)}€).";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId });
        }

        var oddsMap = await CarregarOddsAsync(client, jogosElegiveis);

        var jogosComOdds = jogosElegiveis.Where(j => oddsMap.ContainsKey(j.CodigoJogo)).ToList();
        if (jogosComOdds.Count == 0)
        {
            TempData["Mensagem"]     = "Não foi possível obter odds para os jogos selecionados.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId });
        }

        // Pesos de distribuição por modo
        var (w1, wX) = ModoDistribuicao switch
        {
            "conservador" => (60, 20),
            "agressivo"   => (33, 34),
            _             => (45, 25)
        };

        var rng              = new Random();
        var criadas          = 0;
        var criadasSimples   = 0;
        var criadasMultiplas = 0;
        var falhadas         = 0;
        var falhadasPorSaldo = 0;
        var montante         = 0m;
        var retorno          = 0m;
        var erros            = new List<string>();

        for (var i = 0; i < numApostas; i++)
        {
            var val = Math.Round(vMin + (decimal)(rng.NextDouble() * (double)(vMax - vMin)), 2);

            // 20% de probabilidade de gerar múltipla (mín. 2 jogos disponíveis)
            var gerarMultipla = jogosComOdds.Count >= 2 && rng.Next(100) < 20;

            if (gerarMultipla)
            {
                // Seleccionar 2-3 jogos distintos
                var nSel   = jogosComOdds.Count >= 3 && rng.Next(2) == 0 ? 3 : 2;
                var picked = jogosComOdds.OrderBy(_ => rng.Next()).Take(nSel).ToList();

                var selecoes = picked.Select(j =>
                {
                    var rr = rng.Next(100);
                    var t  = rr < w1 ? "1" : rr < w1 + wX ? "X" : "2";
                    var o  = oddsMap[j.CodigoJogo];
                    var ov = t == "1" ? o.Odd1 : t == "X" ? o.OddX : o.Odd2;
                    return new { codigoJogo = j.CodigoJogo, tipoAposta = t, oddMomento = ov };
                }).ToList();

                var oddComb = selecoes.Aggregate(1m, (acc, s) => acc * s.oddMomento);

                try
                {
                    var respM = await client.PostAsJsonAsync("api/multiplas", new
                    {
                        utilizadorId  = UtilizadorId,
                        valorApostado = val,
                        selecoes      = selecoes
                    });
                    if (respM.IsSuccessStatusCode)
                    {
                        criadas++;
                        criadasMultiplas++;
                        montante += val;
                        retorno  += val * oddComb;
                    }
                    else
                    {
                        falhadas++;
                        var bodyErr = "";
                        try { bodyErr = await respM.Content.ReadAsStringAsync(); } catch { }
                        var isSaldo = bodyErr.Contains("saldo", StringComparison.OrdinalIgnoreCase)
                                   || bodyErr.Contains("insuficiente", StringComparison.OrdinalIgnoreCase)
                                   || (int)respM.StatusCode == 402;
                        if (isSaldo) falhadasPorSaldo++;
                        if (erros.Count < 5)
                            erros.Add($"#{i + 1}M: HTTP {(int)respM.StatusCode}{(isSaldo ? " (saldo)" : "")}");
                    }
                }
                catch (Exception ex)
                {
                    falhadas++;
                    if (erros.Count < 5)
                        erros.Add($"#{i + 1}M: {ex.Message[..Math.Min(40, ex.Message.Length)]}");
                }
            }
            else
            {
                // Aposta simples
                var jogo = jogosComOdds[rng.Next(jogosComOdds.Count)];
                var r    = rng.Next(100);
                var tipo = r < w1 ? "1" : r < w1 + wX ? "X" : "2";
                var o    = oddsMap[jogo.CodigoJogo];
                var odd  = tipo == "1" ? o.Odd1 : tipo == "X" ? o.OddX : o.Odd2;

                try
                {
                    var resp = await client.PostAsJsonAsync("api/apostas", new
                    {
                        codigoJogo    = jogo.CodigoJogo,
                        utilizadorId  = UtilizadorId,
                        tipoAposta    = tipo,
                        valorApostado = val,
                        oddMomento    = odd
                    });

                    if (resp.IsSuccessStatusCode)
                    {
                        criadas++;
                        criadasSimples++;
                        montante += val;
                        retorno  += val * odd;
                    }
                    else
                    {
                        falhadas++;
                        var bodyErr = "";
                        try { bodyErr = await resp.Content.ReadAsStringAsync(); } catch { }
                        var isSaldo = bodyErr.Contains("saldo", StringComparison.OrdinalIgnoreCase)
                                   || bodyErr.Contains("insuficiente", StringComparison.OrdinalIgnoreCase)
                                   || (int)resp.StatusCode == 402;
                        if (isSaldo) falhadasPorSaldo++;
                        if (erros.Count < 5)
                            erros.Add($"#{i + 1}: HTTP {(int)resp.StatusCode}{(isSaldo ? " (saldo)" : "")}");
                    }
                }
                catch (Exception ex)
                {
                    falhadas++;
                    if (erros.Count < 5)
                        erros.Add($"#{i + 1}: {ex.Message[..Math.Min(40, ex.Message.Length)]}");
                }
            }
        }

        sw.Stop();

        // Obter saldo final para calcular débito real
        decimal? saldoDepois = null;
        try
        {
            var ruDepois = await client.GetAsync($"api/utilizadores/{UtilizadorId}");
            if (ruDepois.IsSuccessStatusCode)
                saldoDepois = (await ruDepois.Content.ReadFromJsonAsync<UtilizadorVm>())?.SaldoAtual;
        }
        catch { /* usa fallback */ }

        var totalDebitado = (saldoDepois.HasValue)
            ? Math.Round(Math.Max(0m, saldoAntes.Value - saldoDepois.Value), 2)
            : Math.Round(montante, 2);

        var resultado = new SimuladorResultadoVm
        {
            TotalTentadas            = numApostas,
            TotalCriadas             = criadas,
            TotalFalhadas            = falhadas,
            FalhadasPorSaldo         = falhadasPorSaldo,
            MontanteTotalApostado    = Math.Round(montante, 2),
            RetornoPotencialAgregado = Math.Round(retorno, 2),
            SaldoAntes               = saldoAntes,
            SaldoDepois              = saldoDepois,
            TotalDebitado            = totalDebitado,
            UtilizadoresEnvolvidos   = 1,
            DuracaoMs                = sw.ElapsedMilliseconds,
            Erros                    = erros
        };

        TempData["SimuladorResultado"] = JsonSerializer.Serialize(resultado);

        var debitMsg = totalDebitado.ToString("F2", CultureInfo.InvariantCulture);
        var saldoMsg = (saldoAntes.HasValue && saldoDepois.HasValue)
            ? $" · saldo {saldoAntes.Value.ToString("F2", CultureInfo.InvariantCulture)}€ → {saldoDepois.Value.ToString("F2", CultureInfo.InvariantCulture)}€"
            : "";
        var detalheTipo = criadasMultiplas > 0
            ? $" ({criadasSimples} simples + {criadasMultiplas} múltiplas)"
            : "";
        TempData["Mensagem"]     = $"Simulador concluído: {criadas}/{numApostas} apostas criadas{detalheTipo} · {debitMsg}€ debitados{saldoMsg}.";
        TempData["MensagemTipo"] = criadas > 0 ? "success" : "error";

        return RedirectToPage(new { utilizadorId = UtilizadorId });
    }

    // ── Carregamento de dados ─────────────────────────────────────────────────

    private async Task CarregarDadosAsync()
    {
        var client = _http.CreateClient("BetStrikeApi");

        // Retry para falhas transitórias durante o startup da API (máx 3 tentativas, backoff 400/800 ms)
        const int maxRetries = 3;
        for (var attempt = 0; attempt < maxRetries; attempt++)
        {
            if (attempt > 0)
                await Task.Delay(TimeSpan.FromMilliseconds(400 * attempt));

            try
            {
                var tTodos   = client.GetFromJsonAsync<List<JogoVm>>("api/jogos");
                var tApost   = client.GetFromJsonAsync<List<ApostaVm>>($"api/apostas?utilizadorId={UtilizadorId}");
                var respUser = client.GetAsync($"api/utilizadores/{UtilizadorId}");

                await Task.WhenAll(tTodos, tApost, respUser);

                var todosDaApi = await tTodos ?? new();

                // Auto-detectar jornada ativa (jogos 1/2 mais recentes; fallback: jornada mais recente)
                var jornadaAtiva = DetectarJornadaAtiva(todosDaApi);
                Jornada = jornadaAtiva?.Numero;
                Ano     = jornadaAtiva?.Ano;

                var jogosJornada = jornadaAtiva != null
                    ? todosDaApi.Where(j => { var k = GetJornadaChave(j.CodigoJogo); return k?.Ano == jornadaAtiva.Ano && k?.Numero == jornadaAtiva.Numero; }).ToList()
                    : todosDaApi.ToList();

                JogosAll = jogosJornada;
                Jogos    = jogosJornada.Where(j => j.Estado is 1 or 2).ToList();

                var ru = await respUser;
                if (ru.IsSuccessStatusCode)
                    Utilizador = await ru.Content.ReadFromJsonAsync<UtilizadorVm>();

                var todasApostas  = await tApost ?? new();
                var codigosAtivos = new HashSet<string>(jogosJornada.Select(j => j.CodigoJogo));
                UltimasApostas    = todasApostas
                    .Where(a => a.CodigoJogo != null && codigosAtivos.Contains(a.CodigoJogo))
                    .OrderByDescending(a => a.DataHora)
                    .Take(20)
                    .ToList();

                // Carregar múltiplas do utilizador (só as que têm selecções nesta jornada)
                try
                {
                    var multiplas = await client.GetFromJsonAsync<List<MultiplaApiVm>>(
                        $"api/multiplas?utilizadorId={UtilizadorId}",
                        new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                        ?? new();
                    UltimasMultiplas = multiplas
                        .Where(m => m.Selecoes.Any(s => codigosAtivos.Contains(s.CodigoJogo)))
                        .OrderByDescending(m => m.DataHora)
                        .Take(20)
                        .Select(m => new MultiplaVm
                        {
                            Id              = m.Id,
                            ValorApostado   = m.ValorApostado,
                            OddCombinada    = m.OddCombinada,
                            PremioPotencial = m.PremioPotencial,
                            Estado          = m.Estado,
                            EstadoDescricao = m.EstadoDescricao,
                            DataHora        = m.DataHora,
                            Selecoes        = m.Selecoes.Select(s => new MultiplaSelecaoVm
                            {
                                CodigoJogo         = s.CodigoJogo,
                                TipoAposta         = s.TipoAposta,
                                OddMomento         = s.OddMomento,
                                Resultado          = s.Resultado,
                                ResultadoDescricao = s.ResultadoDescricao
                            }).ToList()
                        }).ToList();
                }
                catch { /* múltiplas não críticas — continua sem elas */ }

                var oddsResult = await CarregarOddsAsync(client, Jogos);
                OddsPorJogo = oddsResult;
                if (oddsResult.Count == 0 && Jogos.Count > 0)
                    AvisoOdds = "Não foi possível carregar odds para alguns jogos.";
                JornadaHub = CalcularJornadaHub(jogosJornada, Jornada, Ano);
                return;
            }
            catch when (attempt < maxRetries - 1)
            {
                // falha transitória; nova tentativa em breve
            }
            catch
            {
                ApiDisponivel = false;
            }
        }
    }

    // ── Jornada Hub — cálculo do contexto ────────────────────────────────────

    private static JornadaHubVm CalcularJornadaHub(List<JogoVm> todos, int? jornadaFiltro = null, int? anoFiltro = null)
    {
        var vivos       = todos.Count(j => j.Estado == 2);
        var agendados   = todos.Count(j => j.Estado == 1);
        var finalizados = todos.Count(j => j.Estado == 3);
        var cancelados  = todos.Count(j => j.Estado == 4);

        // Inferir jornada e ano — usa a mais frequente nos códigos de jogo
        int? jornadaNum = null;
        int? ano        = null;

        var contagem = new Dictionary<(int a, int n), int>();
        foreach (var j in todos)
        {
            var parts = j.CodigoJogo.Split('-');
            if (parts.Length >= 3 && parts[0] == "FUT" && parts[2].Length >= 2
                && int.TryParse(parts[1], out var a) && int.TryParse(parts[2][..2], out var n))
            {
                var key = (a, n);
                contagem[key] = contagem.GetValueOrDefault(key, 0) + 1;
            }
        }
        if (contagem.Any())
        {
            var best = contagem.MaxBy(kv => kv.Value).Key;
            ano        = best.a;
            jornadaNum = best.n;
        }

        // Filtro explícito tem prioridade sobre inferência
        if (jornadaFiltro.HasValue)
            jornadaNum = jornadaFiltro.Value;

        if (anoFiltro.HasValue)
            ano = anoFiltro.Value;

        string epoca = ano.HasValue
            ? $"{ano}/{(ano + 1) % 100:D2}"
            : "—";

        string estadoDesc, estadoClasse;
        if (!todos.Any())
        {
            estadoDesc   = "Sem Dados";
            estadoClasse = "hub-estado-vazio";
        }
        else if (vivos > 0)
        {
            estadoDesc   = "Em Direto";
            estadoClasse = "hub-estado-live";
        }
        else if (agendados > 0 && finalizados == 0 && vivos == 0)
        {
            estadoDesc   = "Publicada";
            estadoClasse = "hub-estado-publicada";
        }
        else if (agendados == 0 && vivos == 0 && finalizados > 0 && cancelados == 0)
        {
            estadoDesc   = "Finalizada";
            estadoClasse = "hub-estado-finalizada";
        }
        else if (cancelados > 0 && agendados == 0 && vivos == 0 && finalizados == 0)
        {
            estadoDesc   = "Cancelada";
            estadoClasse = "hub-estado-cancelada";
        }
        else if (cancelados > 0 && (agendados > 0 || vivos > 0))
        {
            estadoDesc   = "Parcial";
            estadoClasse = "hub-estado-cancelada";
        }
        else
        {
            estadoDesc   = "Ativa";
            estadoClasse = "hub-estado-publicada";
        }

        return new JornadaHubVm
        {
            Numero              = jornadaNum,
            Ano                 = ano,
            Epoca               = epoca,
            EstadoDescricao     = estadoDesc,
            EstadoClasse        = estadoClasse,
            TotalJogos          = todos.Count,
            JogosVivos          = vivos,
            JogosAgendados      = agendados,
            JogosFinalizados    = finalizados,
            JogosCancelados     = cancelados,
            UltimaSincronizacao = DateTime.Now,
            ApostasDisponiveis  = vivos > 0 || agendados > 0
        };
    }

    // ── Detetar jornada ativa ─────────────────────────────────────────────────

    private static JornadaChave? DetectarJornadaAtiva(List<JogoVm> todos)
    {
        // Prefere a jornada mais recente com jogos agendados (1) ou em direto (2)
        var comAtivos = todos
            .Where(j => j.Estado is 1 or 2)
            .Select(j => GetJornadaChave(j.CodigoJogo))
            .Where(k => k != null)
            .Select(k => k!)
            .Distinct()
            .OrderByDescending(k => k.Ano).ThenByDescending(k => k.Numero)
            .FirstOrDefault();
        if (comAtivos != null) return comAtivos;

        // Fallback: jornada mais recente de qualquer estado
        return todos
            .Select(j => GetJornadaChave(j.CodigoJogo))
            .Where(k => k != null)
            .Select(k => k!)
            .Distinct()
            .OrderByDescending(k => k.Ano).ThenByDescending(k => k.Numero)
            .FirstOrDefault();
    }

    // ── Helpers: extrair dados do código de jogo (FUT-AAAA-JJNN) ─────────────

    private static JornadaChave? GetJornadaChave(string codigoJogo)
    {
        var parts = codigoJogo.Split('-');
        return parts.Length >= 3 && parts[0] == "FUT" && parts[2].Length >= 2
               && int.TryParse(parts[1], out var a) && int.TryParse(parts[2][..2], out var n)
               ? new JornadaChave(a, n)
               : null;
    }

    // ── Odds via backend (fonte canónica) ─────────────────────────────────────

    private static async Task<Dictionary<string, OddsJogo>> CarregarOddsAsync(
        HttpClient client, List<JogoVm> jogos)
    {
        if (jogos.Count == 0) return new();
        try
        {
            var resp = await client.PostAsJsonAsync("api/odds/lote", new
            {
                codigosJogo = jogos.Select(j => j.CodigoJogo).ToList()
            });
            if (!resp.IsSuccessStatusCode) return new();

            var lista = await resp.Content.ReadFromJsonAsync<List<OddsApiVm>>(
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (lista is null) return new();

            return lista.ToDictionary(
                o => o.CodigoJogo,
                o => new OddsJogo { Odd1 = o.OddCasa, OddX = o.OddEmpate, Odd2 = o.OddFora });
        }
        catch
        {
            return new();
        }
    }
}
