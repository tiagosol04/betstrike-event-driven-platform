namespace PlataformaResultados.Domain.Exceptions;

public sealed class InvalidGameDataException : DomainException
{
    public InvalidGameDataException(string message) : base(message)
    {
    }
}