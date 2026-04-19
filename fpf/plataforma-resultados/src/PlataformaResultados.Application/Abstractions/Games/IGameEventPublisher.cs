using PlataformaResultados.Domain.Entities;

namespace PlataformaResultados.Application.Abstractions.Games;

public interface IGameEventPublisher
{
    Task PublishCreatedAsync(
        Game game, 
        string competicao, 
        CancellationToken cancellationToken = default);

    Task PublishUpdatedAsync(
        Game game, 
        string competicao, 
        CancellationToken cancellationToken = default);

    Task PublishFinishedAsync(
        Game game, 
        string competicao, 
        CancellationToken cancellationToken = default);
}