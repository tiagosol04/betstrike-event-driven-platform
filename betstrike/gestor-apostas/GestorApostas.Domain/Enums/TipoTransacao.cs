namespace GestorApostas.Domain.Enums
{
    /// <summary>
    /// Tipos de transação financeira no sistema de pagamentos.
    /// AP = Débito de Aposta (quando a aposta é registada)
    /// PG = Pagamento de Prémio (aposta ganha)
    /// RE = Reembolso (aposta anulada)
    /// DE = Depósito (carregamento de saldo)
    /// LV = Levantamento (retirada de saldo)
    /// </summary>
    public enum TipoTransacao
    {
        AP = 1,
        PG = 2,
        RE = 3,
        DE = 4,
        LV = 5
    }
}
