using Apostadores.Simulator.Metrics;
using Apostadores.Simulator.Models;
using Microsoft.Extensions.Options;

namespace Apostadores.Simulator.Services;

public sealed class BettingSimulationWorker : BackgroundService
{
    private readonly GestorApostasClient _client;
    private readonly FakeUserFactory _fakeUserFactory;
    private readonly BettingStrategy _strategy;
    private readonly SimpleRateLimiter _rateLimiter;
    private readonly SimulatorOptions _options;
    private readonly SimulationControl _simulationControl;
    private readonly ILogger<BettingSimulationWorker> _logger;

    private readonly List<FakeUser> _fakeUsers = new();

    public BettingSimulationWorker(
        GestorApostasClient client,
        FakeUserFactory fakeUserFactory,
        BettingStrategy strategy,
        SimpleRateLimiter rateLimiter,
        SimulationControl simulationControl,
        IOptions<SimulatorOptions> options,
        ILogger<BettingSimulationWorker> logger)
    {
        _client = client;
        _fakeUserFactory = fakeUserFactory;
        _strategy = strategy;
        _rateLimiter = rateLimiter;
        _options = options.Value;
        _logger = logger;
        _simulationControl = simulationControl;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Simulador de apostadores está desativado.");
            return;
        }

        _logger.LogInformation(
            "Simulador de apostadores iniciado. Mode={Mode}, BaseUrl={BaseUrl}, FakeUsers={FakeUsers}",
            _options.Mode,
            _options.BaseUrl,
            _options.NumberOfFakeUsers);

        await WaitForApiAsync(stoppingToken);
        await EnsureFakeUsersAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (_simulationControl.TryReservarUmaAposta())
                {
                    await SimularApostaAsync(stoppingToken);

                    await Task.Delay(
                        TimeSpan.FromMilliseconds(300),
                        stoppingToken);

                    continue;
                }

                if (!_options.AutoMode)
                {
                    await Task.Delay(
                        TimeSpan.FromMilliseconds(500),
                        stoppingToken);

                    continue;
                }

                if (!_rateLimiter.CanExecute(_options.MaxBetsPerMinute))
                {
                    _logger.LogInformation(
                        "Limite de {MaxBetsPerMinute} apostas/minuto atingido. A aguardar.",
                        _options.MaxBetsPerMinute);

                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    continue;
                }

                await SimularApostaAsync(stoppingToken);

                await Task.Delay(
                    _strategy.EscolherDelay(),
                    stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Simulador de apostadores a terminar.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro no ciclo de simulação de apostas.");

                SimulatorMetrics.ApostasFalhadasTotal
                    .WithLabels("erro_simulador")
                    .Inc();

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task WaitForApiAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await _client.ObterJogosAsync(cancellationToken);

                _logger.LogInformation("Ligação ao gestor-apostas-api estabelecida.");
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "gestor-apostas-api ainda não está disponível. Nova tentativa em 3 segundos.");

                await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
            }
        }
    }

    private async Task EnsureFakeUsersAsync(CancellationToken cancellationToken)
    {
        _fakeUsers.Clear();

        _logger.LogInformation(
            "A criar apostadores fake para esta execução. Pretendidos={Pretendidos}",
            _options.NumberOfFakeUsers);

        var requests = _fakeUserFactory.CriarRequests();

        foreach (var request in requests.Take(_options.NumberOfFakeUsers))
        {
            var createdUser = await _client.CriarUtilizadorAsync(
                request,
                cancellationToken);

            if (createdUser is null || createdUser.Id <= 0)
            {
                _logger.LogWarning(
                    "Não foi possível registar o utilizador fake {Email}",
                    request.Email);

                continue;
            }

            _fakeUsers.Add(new FakeUser
            {
                UtilizadorId = createdUser.Id,
                Nome = string.IsNullOrWhiteSpace(createdUser.Nome)
                    ? request.Nome
                    : createdUser.Nome,
                Email = string.IsNullOrWhiteSpace(createdUser.Email)
                    ? request.Email
                    : createdUser.Email,
                Profile = FakeUserFactory.GetProfileFromName(request.Nome)
            });
        }

        SimulatorMetrics.FakeUsersTotal.Set(_fakeUsers.Count);

        _logger.LogInformation(
            "Apostadores fake prontos. Count={Count}",
            _fakeUsers.Count);
    }

    private async Task SimularApostaAsync(CancellationToken cancellationToken)
    {
        if (_fakeUsers.Count == 0)
        {
            _logger.LogWarning("Sem apostadores fake disponíveis.");
            SimulatorMetrics.ApostasFalhadasTotal
                .WithLabels("sem_utilizadores")
                .Inc();
            return;
        }

        var jogos = await _client.ObterJogosAsync(cancellationToken);

        var jogosElegiveis = jogos
            .Where(j => j.Estado == 1 || (_options.AllowLiveBets && j.Estado == 2))
            .ToList();

        SimulatorMetrics.JogosElegiveis.Set(jogosElegiveis.Count);

        if (jogosElegiveis.Count == 0)
        {
            _logger.LogInformation("Sem jogos elegíveis para aposta.");
            SimulatorMetrics.ApostasFalhadasTotal
                .WithLabels("sem_jogos")
                .Inc();
            return;
        }

        var user = _strategy.EscolherUtilizador(_fakeUsers);
        var jogo = _strategy.EscolherJogo(jogosElegiveis);

        if (jogo is null)
        {
            SimulatorMetrics.ApostasFalhadasTotal
                .WithLabels("sem_jogo_escolhido")
                .Inc();
            return;
        }

        var odds = await _client.ObterOddsAsync(
    jogo.CodigoJogo,
    cancellationToken);

        if (odds is null)
        {
            _logger.LogWarning(
                "Jogo {CodigoJogo} ignorado porque não foi possível obter odds.",
                jogo.CodigoJogo);

            SimulatorMetrics.ApostasFalhadasTotal
                .WithLabels("sem_odds")
                .Inc();

            return;
        }

        var tipoAposta = _strategy.EscolherTipoApostaComOdds(
            user.Profile,
            odds);

        var odd = _strategy.ObterOdd(
            odds,
            tipoAposta);

        if (odd <= 1.0m)
        {
            _logger.LogWarning(
                "Jogo {CodigoJogo} ignorado porque a odd para {TipoAposta} é inválida. Odd={Odd}",
                jogo.CodigoJogo,
                tipoAposta,
                odd);

            SimulatorMetrics.ApostasFalhadasTotal
                .WithLabels("odd_invalida")
                .Inc();

            return;
        }

        var valor = _strategy.EscolherValor(user.Profile);

        var request = new CriarApostaRequest
        {
            UtilizadorId = user.UtilizadorId,
            CodigoJogo = jogo.CodigoJogo,
            TipoAposta = tipoAposta,
            ValorApostado = valor,
            OddMomento = odd
        };

        SimulatorMetrics.ApostasTentadasTotal.Inc();

        var criada = await _client.CriarApostaAsync(
            request,
            cancellationToken);

        if (!criada)
        {
            SimulatorMetrics.ApostasFalhadasTotal
                .WithLabels("api_rejeitou")
                .Inc();

            return;
        }

        SimulatorMetrics.ApostasCriadasTotal
            .WithLabels(
                user.Profile.ToString(),
                tipoAposta)
            .Inc();

        _logger.LogInformation(
            "Aposta fake criada. User={User}, Perfil={Perfil}, Jogo={CodigoJogo}, Tipo={TipoAposta}, Valor={Valor}, Odd={Odd}",
            user.Nome,
            user.Profile,
            jogo.CodigoJogo,
            tipoAposta,
            valor,
            odd);
        }
}