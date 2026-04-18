using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;

namespace GestorApostas.Application.IRepository
{
    /// <summary>
    /// Contrato para acesso a dados de apostas via Stored Procedures.
    /// </summary>
    public interface IApostaRepository
    {
        /// <summary>Insere uma nova aposta e debita o saldo (transação AP).</summary>
        Task<int> InserirAsync(Aposta aposta);

        /// <summary>Cancela uma aposta pendente e devolve o valor ao saldo.</summary>
        Task CancelarAsync(int apostaId);

        /// <summary>Resolve todas as apostas pendentes de um jogo finalizado.</summary>
        Task ResolverApostasJogoAsync(string codigoJogo);

        /// <summary>Obtém uma aposta por ID.</summary>
        Task<Aposta?> ObterPorIdAsync(int id);

        /// <summary>Lista apostas com filtros opcionais.</summary>
        Task<IEnumerable<Aposta>> ListarAsync(int? utilizadorId, string? codigoJogo, EstadoAposta? estado, DateTime? dataInicio, DateTime? dataFim);
    }
}
