using GestorApostas.Domain.Entities;

namespace GestorApostas.Application.Services.UtilizadorService
{
    public interface IUtilizadorService
    {
        Task<int> CriarAsync(string nome, string email);
        Task<Utilizador> ObterPorIdAsync(int id);
        Task DepositarAsync(int utilizadorId, decimal valor);
        Task<decimal> ObterSaldoAsync(int utilizadorId);
    }
}