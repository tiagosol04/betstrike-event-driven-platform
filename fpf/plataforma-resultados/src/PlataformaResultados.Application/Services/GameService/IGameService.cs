using PlataformaResultados.Application.Dtos;
using PlataformaResultados.Domain.Enums;

namespace PlataformaResultados.Application.Services.GameService;

public interface IGameService
{
    Task<GameDto> CreateAsync(CreateGameDto dto, CancellationToken cancellationToken = default);

    Task<GameDto> UpdateAsync(
        string codigoJogo, 
        UpdateGameDto dto, 
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<GameListItemDto>> GetAllAsync(
        DateOnly? dataJogo = null,
        GameStatus? estado = null,
        CancellationToken cancellationToken = default);

    Task<GameDto?> GetByCodeAsync(
        string codigoJogo, 
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string codigoJogo, 
        CancellationToken cancellationToken = default);
}