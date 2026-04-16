namespace GestorApostas.Domain.Exceptions
{
    /// <summary>
    /// Exceção base para violações de regras de negócio.
    /// Capturada nos controllers para devolver respostas HTTP adequadas.
    /// </summary>
    public class DomainException : Exception
    {
        public DomainException(string message) : base(message) { }
    }

    /// <summary>Recurso não encontrado (404)</summary>
    public class NotFoundException : DomainException
    {
        public NotFoundException(string message) : base(message) { }
    }

    /// <summary>Conflito de dados - duplicado, estado inválido, etc. (409)</summary>
    public class ConflictException : DomainException
    {
        public ConflictException(string message) : base(message) { }
    }

    /// <summary>Regra de negócio violada - saldo insuficiente, transição inválida, etc. (422)</summary>
    public class BusinessRuleException : DomainException
    {
        public BusinessRuleException(string message) : base(message) { }
    }
}
