using GestorApostas.Domain.Entities;

namespace GestorApostas.Application.IRepository
{
    public interface IMultiplaRepository
    {
        /// <summary>Criação atómica: valida saldo, insere cabeça + selecções, debita saldo, cria transação AP.</summary>
        Task<int>   InserirMultiplaAsync(MultiplaAposta multipla);
        /// <summary>Marca selecções pendentes deste jogo como Anuladas (resultado=2).</summary>
        Task        AnularSelecoesPorJogoAsync(string codigoJogo);
        /// <summary>Calcula e grava resultado (1=Ganha/0=Perdida) para selecções de jogo finalizado.</summary>
        Task        ResolverSelecoesPorResultadoAsync(string codigoJogo, int golosCasa, int golosFora);
        /// <summary>Lê contagens de selecções e resolve a múltipla (paga prémio ou reembolsa).</summary>
        Task        ResolverMultiplaAsync(int multiplaId);
        Task<IEnumerable<MultiplaAposta>> ListarPorUtilizadorAsync(int utilizadorId);
        /// <summary>IDs de múltiplas com selecções pendentes para este jogo.</summary>
        Task<IEnumerable<int>> ObterMultiplaIdsPorCodigoJogoAsync(string codigoJogo);
    }
}
