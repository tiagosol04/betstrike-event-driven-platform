namespace PlataformaResultados.Domain.Exceptions;

public class InvalidGameStateTransitionException : DomainException
{
    public InvalidGameStateTransitionException(string message) : base(message)
    {
    }
}