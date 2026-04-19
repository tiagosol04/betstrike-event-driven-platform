using GestorApostas.Domain.Entities;

namespace GestorApostas.Application.IRepository
{
    public interface IUtilizadorRepository
    {
        Task<int> CriarAsync(Utilizador utilizador);
        Task<Utilizador?> ObterPorIdAsync(int id);
        Task<decimal> ObterSaldoAsync(int utilizadorId);
        Task DepositarAsync(int utilizadorId, decimal valor);
    }
}