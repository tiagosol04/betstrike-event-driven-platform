namespace GestorApostas.Domain.Entities
{
    /// <summary>
    /// Utilizador da plataforma BetStrike.
    /// Ao criar um utilizador, deve ser criado automaticamente o registo
    /// de Saldo_Utilizador na BD Pagamentos com saldo inicial de 50.00€.
    /// </summary>
    public class Utilizador
    {
        public int Id { get; set; }

        public string Nome { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public DateTime DataRegisto { get; set; }

        // --- Campo auxiliar, preenchido via consulta ao sistema de pagamentos ---

        /// <summary>Saldo atual do utilizador (vem da BD Pagamentos)</summary>
        public decimal? SaldoAtual { get; set; }
    }
}
