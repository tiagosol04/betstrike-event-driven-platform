namespace GestorApostas.Domain.Enums
{
    /// <summary>
    /// Estados possíveis de uma aposta.
    /// Pendente → Ganha (jogo finalizado, aposta correta)
    /// Pendente → Perdida (jogo finalizado, aposta errada)
    /// Pendente → Anulada (jogo cancelado/adiado ou cancelamento manual)
    /// </summary>
    public enum EstadoAposta
    {
        Pendente = 1,
        Ganha = 2,
        Perdida = 3,
        Anulada = 4
    }
}
