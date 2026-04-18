using GestorApostas.Domain.Entities;

namespace GestorApostas.Application.Services.UtilizadorService
{
    /// <summary>
    /// Contrato para acesso a dados de utilizadores via Stored Procedures.
    /// A criação de utilizador deve ser atómica: cria na BD Apostas + saldo na BD Pagamentos.
    /// </summary>
    public interface IUtilizadorRepository
    {
        /// <summary>
        /// Cria utilizador na BD Apostas e registo de saldo (50€) na BD Pagamentos.
        /// Deve ser atómico — se um falhar, ambos revertem.
        /// </summary>
        Task<int> CriarAsync(Utilizador utilizador);

        /// <summary>Obtém utilizador por ID.</summary>
        Task<Utilizador?> ObterPorIdAsync(int id);

        /// <summary>Obtém o saldo atual do utilizador (consulta à BD Pagamentos).</summary>
        Task<decimal> ObterSaldoAsync(int utilizadorId);
    }
}
