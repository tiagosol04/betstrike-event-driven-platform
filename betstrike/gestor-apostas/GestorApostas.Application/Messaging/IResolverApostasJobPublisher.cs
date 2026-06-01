namespace GestorApostas.Application.Messaging;

public interface IResolverApostasJobPublisher
{
    Task PublishAsync(
        string codigoJogo,
        CancellationToken cancellationToken = default);
}