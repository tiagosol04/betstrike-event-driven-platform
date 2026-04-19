using PlataformaResultados.Domain.Enums;

namespace PlataformaResultados.Application.Dtos;

public sealed class GameDto
{
    public int Id { get; set; }

    public string CodigoJogo { get; set; } = string.Empty;

    public DateOnly DataJogo { get; set; }

    public TimeOnly HoraInicio { get; set; }

    public string EquipaCasa { get; set; } = string.Empty;

    public string EquipaFora { get; set; } = string.Empty;

    public string Competicao { get; set; } = string.Empty;

    public int GolosCasa { get; set; }

    public int GolosFora { get; set; }

    public GameStatus Estado { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}