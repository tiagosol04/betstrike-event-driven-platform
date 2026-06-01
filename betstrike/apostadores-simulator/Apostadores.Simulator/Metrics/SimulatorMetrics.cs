using Prometheus;

namespace Apostadores.Simulator.Metrics;

public static class SimulatorMetrics
{
    public static readonly Counter ApostasTentadasTotal = Prometheus.Metrics
        .CreateCounter(
            "betstrike_simulator_apostas_tentadas_total",
            "Total de apostas tentadas pelo simulador.");

    public static readonly Counter ApostasCriadasTotal = Prometheus.Metrics
        .CreateCounter(
            "betstrike_simulator_apostas_criadas_total",
            "Total de apostas criadas com sucesso pelo simulador.",
            new CounterConfiguration
            {
                LabelNames = new[] { "perfil", "tipo_aposta" }
            });

    public static readonly Counter ApostasFalhadasTotal = Prometheus.Metrics
        .CreateCounter(
            "betstrike_simulator_apostas_falhadas_total",
            "Total de apostas que falharam no simulador.",
            new CounterConfiguration
            {
                LabelNames = new[] { "motivo" }
            });

    public static readonly Gauge FakeUsersTotal = Prometheus.Metrics
        .CreateGauge(
            "betstrike_simulator_fake_users_total",
            "Número de utilizadores fake usados pelo simulador.");

    public static readonly Gauge JogosElegiveis = Prometheus.Metrics
        .CreateGauge(
            "betstrike_simulator_jogos_elegiveis",
            "Número de jogos elegíveis para apostas no ciclo atual.");
}