namespace gestor_apostas.Dtos.Common
{
    /// <summary>
    /// Resposta de erro padronizada para toda a API.
    /// Garante consistência nas mensagens de erro devolvidas ao cliente.
    /// </summary>
    public class ErrorResponse
    {
        public int StatusCode { get; set; }
        public string Mensagem { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;

        public ErrorResponse(int statusCode, string mensagem)
        {
            StatusCode = statusCode;
            Mensagem = mensagem;
        }
    }

    /// <summary>
    /// Resposta de sucesso para operações de criação.
    /// </summary>
    public class CriadoResponse
    {
        public int Id { get; set; }
        public string Mensagem { get; set; } = string.Empty;

        public CriadoResponse(int id, string mensagem)
        {
            Id = id;
            Mensagem = mensagem;
        }
    }
}
