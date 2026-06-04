using GestorApostas.Domain.Enums;

namespace GestorApostas.Application.Messaging;

public static class PrioridadeJob
{
    public const byte Baixa = 1;
    public const byte Normal = 5;
    public const byte Alta = 9;

    // Thresholds de impacto operacional
    public const int ThresholdApostasPendentes = 10;
    public const decimal ThresholdVolumeApostado = 100m;

    public static byte Calcular(
        EstadoJogo estadoJogo,
        int? apostasPendentes,
        decimal? volumeApostado)
    {
        // Cancelamento → reembolso urgente, sempre crítico
        if (estadoJogo == EstadoJogo.Cancelado)
            return Alta;

        // Pico de carga ou elevado impacto financeiro
        if (apostasPendentes >= ThresholdApostasPendentes
            || volumeApostado >= ThresholdVolumeApostado)
            return Alta;

        return Normal;
    }

    public static string NomePrioridade(byte prioridade) => prioridade switch
    {
        >= 8 => "Alta",
        >= 4 => "Normal",
        _ => "Baixa"
    };
}
