using Microsoft.EntityFrameworkCore;
using PlataformaResultados.Application.Abstractions.Games;
using PlataformaResultados.Domain.Entities;
using PlataformaResultados.Domain.Enums;
using PlataformaResultados.Infrastructure.Persistence;

namespace PlataformaResultados.Infrastructure.Repositories;

public sealed class GameRepository : IGameRepository
{
    private readonly ResultsDbContext _dbContext;

    public GameRepository(ResultsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> ExistsByCodeAsync(
        string codigoJogo, 
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Games
            .AnyAsync(
            x => x.CodigoJogo == codigoJogo, cancellationToken);
    }

    public async Task AddAsync(
        Game game, 
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Games.AddAsync(game, cancellationToken);
    }

    public async Task<Game?> GetByCodeAsync(
        string codigoJogo, 
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Games
            .FirstOrDefaultAsync(
            x => x.CodigoJogo == codigoJogo, cancellationToken);
    }

    public async Task<IReadOnlyCollection<Game>> GetAllAsync(
        DateOnly? dataJogo = null,
        GameStatus? estado = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Game> query = _dbContext.Games.AsNoTracking();

        if (dataJogo.HasValue)
        {
            query = query.Where(x => x.DataJogo == dataJogo.Value);
        }

        if (estado.HasValue)
        {
            query = query.Where(x => x.Estado == estado.Value);
        }

        return await query
            .OrderBy(x => x.DataJogo)
            .ThenBy(x => x.HoraInicio)
            .ToListAsync(cancellationToken);
    }

    public void Remove(Game game)
    {
        _dbContext.Games.Remove(game);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}