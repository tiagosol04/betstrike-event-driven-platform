using PlataformaResultados.Domain.Enums;

namespace PlataformaResultados.Application.Dtos;

public sealed class UpdateGameDto
{
    public GameStatus Estado { get; set; }

    public int GolosCasa { get; set; }

    public int GolosFora { get; set; }
}