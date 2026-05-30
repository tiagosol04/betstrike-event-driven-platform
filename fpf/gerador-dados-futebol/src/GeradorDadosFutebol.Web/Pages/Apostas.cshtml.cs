using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using GeradorDadosFutebol.Domain.Entities;
using GeradorDadosFutebol.Domain.Enums;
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

// ── Page model ───────────────────────────────────────────────────────────────

public class ApostasModel : PageModel
{
    private readonly IHttpClientFactory   _http;
    private readonly JornadaAtualContexto _jornadaCtx;

    public ApostasModel(IHttpClientFactory http, JornadaAtualContexto jornadaCtx)
    {
        _http       = http;
        _jornadaCtx = jornadaCtx;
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

    // Filtro de jornada — preservado em GET e POST
    [BindProperty(SupportsGet = true)]
    public int? Jornada { get; set; }

    // ── Page state ────────────────────────────────────────────────────────────

    public List<JogoVm>                  Jogos               { get; private set; } = new();
    public List<JogoVm>                  JogosAll            { get; private set; } = new();
    public UtilizadorVm?                 Utilizador          { get; private set; }
    public List<ApostaVm>                UltimasApostas      { get; private set; } = new();
    public Dictionary<string, OddsJogo> OddsPorJogo         { get; private set; } = new();
    public JornadaHubVm?                 JornadaHub          { get; private set; }
    public List<int>                     JornadasDisponiveis { get; private set; } = new();
    public SimuladorResultadoVm?         ResultadoSimulador  { get; private set; }
    public bool   ApiDisponivel { get; private set; } = true;
    public string? Mensagem     { get; private set; }
    public string  MensagemTipo { get; private set; } = "info";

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
                TempData["Mensagem"]     = $"Não foi possível registar a aposta (HTTP {(int)resp.StatusCode}).";
                TempData["MensagemTipo"] = "error";
            }
        }
        catch
        {
            TempData["Mensagem"]     = "Serviço de apostas indisponível. Verifique se o gestor-apostas está em execução.";
            TempData["MensagemTipo"] = "error";
        }

        return RedirectToPage(new { utilizadorId = UtilizadorId, Jornada });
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

        return RedirectToPage(new { utilizadorId = UtilizadorId, Jornada });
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

        return RedirectToPage(new { utilizadorId = UtilizadorId, Jornada });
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

        return RedirectToPage(new { utilizadorId = UtilizadorId, Jornada });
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
            jogosElegiveis = todos.Where(j => j.Estado is 1 or 2).ToList();

            // Respeitar filtro de jornada se selecionado
            if (Jornada.HasValue)
                jogosElegiveis = jogosElegiveis
                    .Where(j => GetJornadaNum(j.CodigoJogo) == Jornada.Value)
                    .ToList();
        }
        catch
        {
            TempData["Mensagem"]     = "Serviço de apostas indisponível.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId, Jornada });
        }

        if (!jogosElegiveis.Any())
        {
            var msgJornada = Jornada.HasValue ? $" (Jornada {Jornada})" : "";
            TempData["Mensagem"]     = $"Não há jogos disponíveis para o simulador{msgJornada}. Gere e publique uma jornada primeiro.";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId, Jornada });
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
            return RedirectToPage(new { utilizadorId = UtilizadorId, Jornada });
        }

        if (saldoAntes < vMin)
        {
            TempData["Mensagem"]     = $"Saldo insuficiente para executar o simulador ({saldoAntes.Value.ToString("F2", CultureInfo.InvariantCulture)}€). Deposite saldo ou reduza o valor mínimo ({vMin.ToString("F2", CultureInfo.InvariantCulture)}€).";
            TempData["MensagemTipo"] = "error";
            return RedirectToPage(new { utilizadorId = UtilizadorId, Jornada });
        }

        var oddsMap = GerarOdds(jogosElegiveis);

        // Pesos de distribuição por modo
        var (w1, wX) = ModoDistribuicao switch
        {
            "conservador" => (60, 20),
            "agressivo"   => (33, 34),
            _             => (45, 25)
        };

        var rng             = new Random();
        var criadas         = 0;
        var falhadas        = 0;
        var falhadasPorSaldo= 0;
        var montante        = 0m;
        var retorno         = 0m;
        var erros           = new List<string>();

        for (var i = 0; i < numApostas; i++)
        {
            var jogo = jogosElegiveis[rng.Next(jogosElegiveis.Count)];
            var r    = rng.Next(100);
            var tipo = r < w1 ? "1" : r < w1 + wX ? "X" : "2";
            var val  = Math.Round(vMin + (decimal)(rng.NextDouble() * (double)(vMax - vMin)), 2);

            if (!oddsMap.TryGetValue(jogo.CodigoJogo, out var o))
                o = new OddsJogo { Odd1 = 2.20m, OddX = 3.30m, Odd2 = 3.10m };

            var odd = tipo == "1" ? o.Odd1 : tipo == "X" ? o.OddX : o.Odd2;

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

        var debitMsg  = totalDebitado.ToString("F2", CultureInfo.InvariantCulture);
        var saldoMsg  = (saldoAntes.HasValue && saldoDepois.HasValue)
            ? $" · saldo {saldoAntes.Value.ToString("F2", CultureInfo.InvariantCulture)}€ → {saldoDepois.Value.ToString("F2", CultureInfo.InvariantCulture)}€"
            : "";
        var jornMsg   = Jornada.HasValue ? $" · Jornada {Jornada}" : "";
        TempData["Mensagem"]     = $"Simulador concluído: {criadas}/{numApostas} apostas criadas · {debitMsg}€ debitados{saldoMsg}{jornMsg}.";
        TempData["MensagemTipo"] = criadas > 0 ? "success" : "error";

        return RedirectToPage(new { utilizadorId = UtilizadorId, Jornada });
    }

    // ── Carregamento de dados ─────────────────────────────────────────────────

    private async Task CarregarDadosAsync()
    {
        var client = _http.CreateClient("BetStrikeApi");
        try
        {
            // Carregar todos os jogos (todos os estados) para o hub
            var tTodos   = client.GetFromJsonAsync<List<JogoVm>>("api/jogos");
            var tApost   = client.GetFromJsonAsync<List<ApostaVm>>($"api/apostas?utilizadorId={UtilizadorId}");
            var respUser = client.GetAsync($"api/utilizadores/{UtilizadorId}");

            await Task.WhenAll(tTodos, tApost, respUser);

            JogosAll = await tTodos ?? new();

            // Extrair lista de jornadas disponíveis a partir dos códigos de jogo
            JornadasDisponiveis = JogosAll
                .Select(j => GetJornadaNum(j.CodigoJogo))
                .Where(n => n.HasValue)
                .Select(n => n!.Value)
                .Distinct()
                .OrderBy(n => n)
                .ToList();

            // Filtrar jogos da jornada selecionada (ou todos se não filtrado)
            var jogosJornada = Jornada.HasValue
                ? JogosAll.Where(j => GetJornadaNum(j.CodigoJogo) == Jornada.Value).ToList()
                : JogosAll;

            // Apostas só disponíveis para jogos Agendados (1) e EmCurso (2) na jornada
            Jogos = jogosJornada.Where(j => j.Estado is 1 or 2).ToList();

            var ru = await respUser;
            if (ru.IsSuccessStatusCode)
                Utilizador = await ru.Content.ReadFromJsonAsync<UtilizadorVm>();

            var todasApostas = await tApost ?? new();
            UltimasApostas  = todasApostas
                .OrderByDescending(a => a.DataHora)
                .Take(6)
                .ToList();

            OddsPorJogo = GerarOdds(Jogos);
            JornadaHub  = CalcularJornadaHub(jogosJornada, Jornada);
        }
        catch
        {
            ApiDisponivel = false;
        }
    }

    // ── Jornada Hub — cálculo do contexto ────────────────────────────────────

    private JornadaHubVm CalcularJornadaHub(List<JogoVm> todos, int? jornadaFiltro = null)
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
        // Contexto do Live Center complementa apenas se não há filtro e não foi inferida
        else if (jornadaNum == null && _jornadaCtx.Jornada != null)
            jornadaNum = _jornadaCtx.Jornada.Numero;

        // Época derivada do ano
        string epoca = ano.HasValue
            ? $"{ano}/{(ano + 1) % 100:D2}"
            : "—";

        // Estado e classe CSS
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
            estadoDesc = _jornadaCtx.Estado switch
            {
                EstadoJornada.Gerada    => "Gerada",
                EstadoJornada.Publicada => "Publicada",
                EstadoJornada.Simulada  => "Finalizada",
                _                       => "Ativa"
            };
            estadoClasse = _jornadaCtx.Estado switch
            {
                EstadoJornada.Gerada    => "hub-estado-gerada",
                EstadoJornada.Publicada => "hub-estado-publicada",
                EstadoJornada.Simulada  => "hub-estado-finalizada",
                _                       => "hub-estado-publicada"
            };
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

    // ── Helper: extrair número de jornada do código (FUT-AAAA-JJNN) ──────────

    private static int? GetJornadaNum(string codigoJogo)
    {
        var parts = codigoJogo.Split('-');
        return parts.Length >= 3 && parts[0] == "FUT" && parts[2].Length >= 2
               && int.TryParse(parts[2][..2], out var n) ? n : null;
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
