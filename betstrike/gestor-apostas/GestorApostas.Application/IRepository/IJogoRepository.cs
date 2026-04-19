using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;

namespace GestorApostas.Application.IRepository
{
    /// <summary>
    /// Contrato para acesso a dados de jogos via Stored Procedures.
    /// Implementado na camada Infrastructure.
    /// </summary>
    public interface IJogoRepository
    {
        /// <summary>Insere um novo jogo. Rejeita se CodigoJogo já existir.</summary>
        Task<int> InserirAsync(Jogo jogo);

        /// <summary>Atualiza estado e/ou golos de um jogo existente.</summary>
        Task AtualizarEstadoResultadoAsync(string codigoJogo, EstadoJogo novoEstado, int? golosCasa, int? golosFora);

        /// <summary>Devolve jogo por ID interno.</summary>
        Task<Jogo?> ObterPorIdAsync(int id);

        /// <summary>Devolve jogo por código, incluindo nº apostas pendentes e volume total.</summary>
        Task<Jogo?> ObterPorCodigoAsync(string codigoJogo);

        /// <summary>Lista jogos com filtros opcionais.</summary>
        Task<IEnumerable<Jogo>> ListarAsync(DateTime? data, EstadoJogo? estado, string? competicao);

        /// <summary>Remove jogo (só se Agendado e sem apostas).</summary>
        Task RemoverAsync(string codigoJogo);
    }
}
