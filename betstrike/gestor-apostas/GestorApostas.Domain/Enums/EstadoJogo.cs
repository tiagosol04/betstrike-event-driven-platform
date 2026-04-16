namespace GestorApostas.Domain.Enums
{
    /// <summary>
    /// Estados possíveis de um jogo de futebol.
    /// Transições válidas: Agendado → EmCurso → Finalizado
    ///                     Agendado → Cancelado
    ///                     Agendado → Adiado
    /// Estados terminais (sem retorno): Finalizado, Cancelado, Adiado
    /// </summary>
    public enum EstadoJogo
    {
        Agendado = 1,
        EmCurso = 2,
        Finalizado = 3,
        Cancelado = 4,
        Adiado = 5
    }
}
