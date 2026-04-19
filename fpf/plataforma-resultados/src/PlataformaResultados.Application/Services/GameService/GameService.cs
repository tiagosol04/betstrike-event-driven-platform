using PlataformaResultados.Application.Abstractions.Games;
using PlataformaResultados.Application.Dtos;
using PlataformaResultados.Application.Exceptions;
using PlataformaResultados.Domain.Entities;
using PlataformaResultados.Domain.Enums;

namespace PlataformaResultados.Application.Services.GameService;

public sealed class GameService : IGameService
{
    private readonly IGameRepository _gameRepository;
    private readonly IGameEventPublisher _gameEventPublisher;

    public GameService(
        IGameRepository gameRepository,
        IGameEventPublisher gameEventPublisher)
    {
        _gameRepository = gameRepository;
        _gameEventPublisher = gameEventPublisher;
    }

    public async Task<GameDto> CreateAsync(
        CreateGameDto dto, 
        CancellationToken cancellationToken = default)
    {
        ValidateCreateDto(dto);

        var alreadyExists = await _gameRepository
            .ExistsByCodeAsync(dto.CodigoJogo, cancellationToken);
        if (alreadyExists)
        {
            throw new ConflictException($"Já existe um jogo com o código '{dto.CodigoJogo}'.");
        }

        var game = Game.Create(
            dto.CodigoJogo,
            dto.DataJogo,
            dto.HoraInicio,
            dto.EquipaCasa,
            dto.EquipaFora,
            GameStatus.Agendado);

        await _gameRepository.AddAsync(game, cancellationToken);
        await _gameRepository.SaveChangesAsync(cancellationToken);

        await _gameEventPublisher.PublishCreatedAsync(game, dto.Competicao, cancellationToken);

        return MapToGameDto(game, dto.Competicao);
    }

    public async Task<GameDto> UpdateAsync(
        string codigoJogo, 
        UpdateGameDto dto, 
        CancellationToken cancellationToken = default)
    {
        ValidateUpdateDto(dto);

        var game = await _gameRepository.GetByCodeAsync(codigoJogo, cancellationToken);
        if (game is null)
        {
            throw new NotFoundException($"Não foi encontrado nenhum jogo com o código '{codigoJogo}'.");
        }

        game.UpdateStatusAndScore(dto.Estado, dto.GolosCasa, dto.GolosFora);

        await _gameRepository.SaveChangesAsync(cancellationToken);

        var competicao = "Primeira Liga";

        if (dto.Estado == GameStatus.Finalizado)
        {
            await _gameEventPublisher.PublishFinishedAsync(game, competicao, cancellationToken);
        }
        else
        {
            await _gameEventPublisher.PublishUpdatedAsync(game, competicao, cancellationToken);
        }

        return MapToGameDto(game, competicao);
    }

    public async Task<IReadOnlyCollection<GameListItemDto>> GetAllAsync(
        DateOnly? dataJogo = null,
        GameStatus? estado = null,
        CancellationToken cancellationToken = default)
    {
        var games = await _gameRepository.GetAllAsync(dataJogo, estado, cancellationToken);

        return games
            .Select(MapToGameListItemDto)
            .ToList();
    }

    public async Task<GameDto?> GetByCodeAsync(string codigoJogo, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigoJogo))
        {
            throw new ArgumentException("O código do jogo é obrigatório.", nameof(codigoJogo));
        }

        var game = await _gameRepository.GetByCodeAsync(codigoJogo, cancellationToken);
        if (game is null)
        {
            return null;
        }

        return MapToGameDto(game, "Primeira Liga");
    }

    public async Task DeleteAsync(string codigoJogo, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigoJogo))
        {
            throw new ArgumentException("O código do jogo é obrigatório.", nameof(codigoJogo));
        }

        var game = await _gameRepository.GetByCodeAsync(codigoJogo, cancellationToken);
        if (game is null)
        {
            throw new NotFoundException($"Não foi encontrado nenhum jogo com o código '{codigoJogo}'.");
        }

        game.EnsureCanBeDeleted();

        _gameRepository.Remove(game);
        await _gameRepository.SaveChangesAsync(cancellationToken);
    }

    private static void ValidateCreateDto(CreateGameDto dto)
    {
        if (dto is null)
        {
            throw new ArgumentNullException(nameof(dto));
        }

        if (string.IsNullOrWhiteSpace(dto.CodigoJogo))
        {
            throw new ArgumentException("O código do jogo é obrigatório.", nameof(dto.CodigoJogo));
        }

        if (string.IsNullOrWhiteSpace(dto.EquipaCasa))
        {
            throw new ArgumentException("A equipa da casa é obrigatória.", nameof(dto.EquipaCasa));
        }

        if (string.IsNullOrWhiteSpace(dto.EquipaFora))
        {
            throw new ArgumentException("A equipa de fora é obrigatória.", nameof(dto.EquipaFora));
        }
    }

    private static void ValidateUpdateDto(UpdateGameDto dto)
    {
        if (dto is null)
        {
            throw new ArgumentNullException(nameof(dto));
        }

        if (dto.GolosCasa < 0 || dto.GolosFora < 0)
        {
            throw new ArgumentException("Os golos não podem ser negativos.");
        }
    }

    private static GameDto MapToGameDto(Game game, string competicao)
    {
        return new GameDto
        {
            Id = game.Id,
            CodigoJogo = game.CodigoJogo,
            DataJogo = game.DataJogo,
            HoraInicio = game.HoraInicio,
            EquipaCasa = game.EquipaCasa,
            EquipaFora = game.EquipaFora,
            Competicao = competicao,
            GolosCasa = game.GolosCasa,
            GolosFora = game.GolosFora,
            Estado = game.Estado,
            CreatedAtUtc = game.CreatedAtUtc,
            UpdatedAtUtc = game.UpdatedAtUtc
        };
    }

    private static GameListItemDto MapToGameListItemDto(Game game)
    {
        return new GameListItemDto
        {
            CodigoJogo = game.CodigoJogo,
            DataJogo = game.DataJogo,
            HoraInicio = game.HoraInicio,
            EquipaCasa = game.EquipaCasa,
            EquipaFora = game.EquipaFora,
            GolosCasa = game.GolosCasa,
            GolosFora = game.GolosFora,
            Estado = game.Estado
        };
    }
}