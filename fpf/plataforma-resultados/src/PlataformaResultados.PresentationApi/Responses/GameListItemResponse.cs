namespace PlataformaResultados.Presentation.Responses;

public sealed class GameListItemResponse
{
    public string CodigoJogo { get; set; } = string.Empty;

    public DateOnly DataJogo { get; set; }

    public TimeOnly HoraInicio { get; set; }

    public string EquipaCasa { get; set; } = string.Empty;

    public string EquipaFora { get; set; } = string.Empty;

    public int GolosCasa { get; set; }

    public int GolosFora { get; set; }

    public int Estado { get; set; }
}