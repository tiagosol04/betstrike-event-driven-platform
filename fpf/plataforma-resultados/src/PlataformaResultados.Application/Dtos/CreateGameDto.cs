namespace PlataformaResultados.Application.Dtos;

public sealed class CreateGameDto
{
    public string CodigoJogo { get; set; } = string.Empty;

    public DateOnly DataJogo { get; set; }

    public TimeOnly HoraInicio { get; set; }

    public string EquipaCasa { get; set; } = string.Empty;

    public string EquipaFora { get; set; } = string.Empty;

    public string Competicao { get; set; } = "Primeira Liga";
}