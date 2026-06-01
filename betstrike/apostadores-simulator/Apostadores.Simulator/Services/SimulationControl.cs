namespace Apostadores.Simulator.Services;

public sealed class SimulationControl
{
    private readonly object _lock = new();

    public int PedidosPendentes { get; private set; }
    public int TotalPedidosRecebidos { get; private set; }
    public int TotalApostasPedidas { get; private set; }
    public int TotalApostasProcessadasManual { get; private set; }

    public void PedirSimulacao(int quantidade)
    {
        lock (_lock)
        {
            PedidosPendentes += quantidade;
            TotalPedidosRecebidos++;
            TotalApostasPedidas += quantidade;
        }
    }

    public bool TryReservarUmaAposta()
    {
        lock (_lock)
        {
            if (PedidosPendentes <= 0)
            {
                return false;
            }

            PedidosPendentes--;
            TotalApostasProcessadasManual++;
            return true;
        }
    }

    public object ObterStatus()
    {
        lock (_lock)
        {
            return new
            {
                pedidosPendentes = PedidosPendentes,
                totalPedidosRecebidos = TotalPedidosRecebidos,
                totalApostasPedidas = TotalApostasPedidas,
                totalApostasProcessadasManual = TotalApostasProcessadasManual
            };
        }
    }
}