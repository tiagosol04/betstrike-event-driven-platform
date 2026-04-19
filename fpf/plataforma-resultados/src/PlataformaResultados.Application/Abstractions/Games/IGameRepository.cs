using GameEntity = PlataformaResultados.Domain.Entities.Game;
using PlataformaResultados.Domain.Enums;

namespace PlataformaResultados.Application.Abstractions.Games;

public interface IGameRepository
{
    Task<bool> ExistsByCodeAsync(
        string codigoJogo, 
        CancellationToken cancellationToken = default);

    Task AddAsync(
        GameEntity game, 
        CancellationToken cancellationToken = default);

    Task<GameEntity?> GetByCodeAsync(
        string codigoJogo, 
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<GameEntity>> GetAllAsync(
        DateOnly? dataJogo = null,
        GameStatus? estado = null,
        CancellationToken cancellationToken = default);

    void Remove(GameEntity game);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}