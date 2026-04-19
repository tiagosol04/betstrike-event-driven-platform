using Microsoft.AspNetCore.Mvc;
using PlataformaResultados.Application.Dtos;
using PlataformaResultados.Application.Services.GameService;
using PlataformaResultados.Domain.Enums;
using PlataformaResultados.Presentation.Requests;
using PlataformaResultados.Presentation.Responses;

namespace PlataformaResultados.Presentation.Controllers;

[ApiController]
[Route("api/jogos")]
public sealed class GamesController : ControllerBase
{
    private readonly IGameService _gameService;

    public GamesController(IGameService gameService)
    {
        _gameService = gameService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(GameResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        [FromBody] CreateGameRequest request,
        CancellationToken cancellationToken)
    {
        var dto = new CreateGameDto
        {
            CodigoJogo = request.Codigo,
            DataJogo = request.Data,
            HoraInicio = request.HoraInicio,
            EquipaCasa = request.EquipaCasa,
            EquipaFora = request.EquipaFora,
            Competicao = string.IsNullOrWhiteSpace(request.Competicao)
        ? "Primeira Liga"
        : request.Competicao
        };

        var result = await _gameService.CreateAsync(dto, cancellationToken);

        return CreatedAtAction(
            nameof(GetByCode),
            new { codigoJogo = result.CodigoJogo },
            MapToResponse(result));
    }

    [HttpPut("{codigoJogo}")]
    [ProducesResponseType(typeof(GameResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        [FromRoute] string codigoJogo,
        [FromBody] UpdateGameRequest request,
        CancellationToken cancellationToken)
    {
        var dto = new UpdateGameDto
        {
            Estado = (GameStatus)request.Estado,
            GolosCasa = request.GolosCasa,
            GolosFora = request.GolosFora
        };

        var result = await _gameService.UpdateAsync(codigoJogo, dto, cancellationToken);

        return Ok(MapToResponse(result));
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<GameListItemResponse>), 
        StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] DateOnly? dataJogo,
        [FromQuery] int? estado,
        CancellationToken cancellationToken)
    {
        GameStatus? estadoFiltro = estado.HasValue ? (GameStatus)estado.Value : null;

        var result = await _gameService.GetAllAsync(dataJogo, estadoFiltro, cancellationToken);

        return Ok(result.Select(MapToListItemResponse));
    }

    [HttpGet("{codigoJogo}")]
    [ProducesResponseType(typeof(GameResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(
        [FromRoute] string codigoJogo,
        CancellationToken cancellationToken)
    {
        var result = await _gameService.GetByCodeAsync(codigoJogo, cancellationToken);

        if (result is null)
        {
            return NotFound();
        }

        return Ok(MapToResponse(result));
    }

    [HttpDelete("{codigoJogo}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(
        [FromRoute] string codigoJogo,
        CancellationToken cancellationToken)
    {
        await _gameService.DeleteAsync(codigoJogo, cancellationToken);
        return NoContent();
    }

    private static GameResponse MapToResponse(GameDto dto)
    {
        return new GameResponse
        {
            Id = dto.Id,
            CodigoJogo = dto.CodigoJogo,
            DataJogo = dto.DataJogo,
            HoraInicio = dto.HoraInicio,
            EquipaCasa = dto.EquipaCasa,
            EquipaFora = dto.EquipaFora,
            Competicao = dto.Competicao,
            GolosCasa = dto.GolosCasa,
            GolosFora = dto.GolosFora,
            Estado = (int)dto.Estado,
            CreatedAtUtc = dto.CreatedAtUtc,
            UpdatedAtUtc = dto.UpdatedAtUtc
        };
    }

    private static GameListItemResponse MapToListItemResponse(GameListItemDto dto)
    {
        return new GameListItemResponse
        {
            CodigoJogo = dto.CodigoJogo,
            DataJogo = dto.DataJogo,
            HoraInicio = dto.HoraInicio,
            EquipaCasa = dto.EquipaCasa,
            EquipaFora = dto.EquipaFora,
            GolosCasa = dto.GolosCasa,
            GolosFora = dto.GolosFora,
            Estado = (int)dto.Estado
        };
    }
}