using System.Text.Json.Serialization;

namespace PlataformaResultados.Presentation.Requests;

public sealed class CreateGameRequest
{
    [JsonPropertyName("codigo")]
    public string Codigo { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public DateOnly Data { get; set; }

    [JsonPropertyName("horaInicio")]
    public TimeOnly HoraInicio { get; set; }

    [JsonPropertyName("equipaCasa")]
    public string EquipaCasa { get; set; } = string.Empty;

    [JsonPropertyName("equipaFora")]
    public string EquipaFora { get; set; } = string.Empty;

    [JsonPropertyName("competicao")]
    public string? Competicao { get; set; }
}