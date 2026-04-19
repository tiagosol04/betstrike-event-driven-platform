namespace PlataformaResultados.Domain.Exceptions;

public class GameCannotBeDeletedException : DomainException
{
    public GameCannotBeDeletedException(string message) : base(message)
    {
    }
}