using GestorApostas.Domain.Enums;

namespace GestorApostas.Application.Messaging;

public interface IResolverApostasJobPublisher
{
    Task PublishAsync(
        string codigoJogo,
        EstadoJogo estado,
        int? golosCasa,
        int? golosFora,
        CancellationToken cancellationToken = default,
        byte prioridade = PrioridadeJob.Normal);
}