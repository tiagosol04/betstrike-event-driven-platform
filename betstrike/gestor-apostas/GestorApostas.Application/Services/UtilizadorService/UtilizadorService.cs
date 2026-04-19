using GestorApostas.Application.IRepository;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Exceptions;

namespace GestorApostas.Application.Services.UtilizadorService
{
    public class UtilizadorService : IUtilizadorService
    {
        private readonly IUtilizadorRepository _utilizadorRepo;

        public UtilizadorService(IUtilizadorRepository utilizadorRepo)
        {
            _utilizadorRepo = utilizadorRepo;
        }

        public async Task<int> CriarAsync(string nome, string email)
        {
            if (string.IsNullOrWhiteSpace(nome))
                throw new BusinessRuleException("O nome do utilizador é obrigatório.");

            if (string.IsNullOrWhiteSpace(email))
                throw new BusinessRuleException("O email do utilizador é obrigatório.");

            var utilizador = new Utilizador
            {
                Nome = nome.Trim(),
                Email = email.Trim().ToLower(),
                DataRegisto = DateTime.Now
            };

            return await _utilizadorRepo.CriarAsync(utilizador);
        }

        public async Task<Utilizador> ObterPorIdAsync(int id)
        {
            var utilizador = await _utilizadorRepo.ObterPorIdAsync(id)
                ?? throw new NotFoundException($"Utilizador #{id} não encontrado.");

            utilizador.SaldoAtual = await _utilizadorRepo.ObterSaldoAsync(id);
            return utilizador;
        }

        public async Task DepositarAsync(int utilizadorId, decimal valor)
        {
            if (valor <= 0)
                throw new BusinessRuleException("O valor do depósito deve ser maior que zero.");

            // Verificar se o utilizador existe
            _ = await _utilizadorRepo.ObterPorIdAsync(utilizadorId)
                ?? throw new NotFoundException($"Utilizador #{utilizadorId} não encontrado.");

            await _utilizadorRepo.DepositarAsync(utilizadorId, valor);
        }

        public async Task<decimal> ObterSaldoAsync(int utilizadorId)
        {
            return await _utilizadorRepo.ObterSaldoAsync(utilizadorId);
        }
    }
}