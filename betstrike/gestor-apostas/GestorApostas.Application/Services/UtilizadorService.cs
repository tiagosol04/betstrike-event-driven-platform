using GestorApostas.Application.Interfaces;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Exceptions;

namespace GestorApostas.Application.Services
{
    public interface IUtilizadorService
    {
        Task<int> CriarAsync(string nome, string email);
        Task<Utilizador> ObterPorIdAsync(int id);
    }

    public class UtilizadorService : IUtilizadorService
    {
        private readonly IUtilizadorRepository _utilizadorRepo;

        public UtilizadorService(IUtilizadorRepository utilizadorRepo)
        {
            _utilizadorRepo = utilizadorRepo;
        }

        /// <summary>
        /// Cria um novo utilizador. Operação atómica:
        /// 1. INSERT na tabela Utilizador (BD Apostas)
        /// 2. INSERT na tabela Saldo_Utilizador (BD Pagamentos) com saldo = 50.00€
        /// Se um falhar, ambos revertem.
        /// </summary>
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

            // Obter saldo atual do sistema de pagamentos
            utilizador.SaldoAtual = await _utilizadorRepo.ObterSaldoAsync(id);

            return utilizador;
        }
    }
}
