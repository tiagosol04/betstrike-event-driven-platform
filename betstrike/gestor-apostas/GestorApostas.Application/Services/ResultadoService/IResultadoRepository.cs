using GestorApostas.Domain.Entities;

namespace GestorApostas.Application.Services.ResultadoService
{
    /// <summary>
    /// Contrato para acesso a dados de resultados via Stored Procedures.
    /// </summary>
    public interface IResultadoRepository
    {
        /// <summary>
        /// Insere o resultado final de um jogo.
        /// Só permitido uma vez por jogo e apenas quando estado = Finalizado.
        /// </summary>
        Task<int> InserirAsync(Resultado resultado);

        /// <summary>Obtém o resultado de um jogo pelo código do jogo.</summary>
        Task<Resultado?> ObterPorCodigoJogoAsync(string codigoJogo);
    }
}
