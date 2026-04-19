namespace PlataformaResultados.Presentation.Requests;

public sealed class UpdateGameRequest
{
    public int Estado { get; set; }

    public int GolosCasa { get; set; }

    public int GolosFora { get; set; }
}