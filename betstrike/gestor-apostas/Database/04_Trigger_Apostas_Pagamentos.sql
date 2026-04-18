-- ============================================================
-- BETSTRIKE — TRIGGER DE INTEGRAÇÃO APOSTAS → PAGAMENTOS
-- 
-- Dispara automaticamente quando o EstadoAposta é alterado.
-- Responsável por créditos (aposta ganha ou anulada).
-- O débito (AP) é feito na sp_InserirAposta, não aqui.
--
-- IMPORTANTE: as duas BDs devem estar no mesmo servidor SQL
-- para que as referências cross-database funcionem.
-- ============================================================

USE Apostas;
GO

CREATE OR ALTER TRIGGER trg_Aposta_EstadoAlterado
ON Aposta
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Só reagir se o EstadoAposta mudou
    IF NOT UPDATE(EstadoAposta)
        RETURN;

    -- Processar cada aposta cujo estado mudou
    -- Usar INSERTED (novo estado) e DELETED (estado anterior)

    -- ========================================
    -- APOSTA GANHA (2): Pagar prémio
    -- Valor = ValorApostado × OddMomento
    -- Criar transação PG + adicionar ao saldo
    -- ========================================
    DECLARE @ApostaIdGanha INT;
    DECLARE @UtilizadorIdGanha INT;
    DECLARE @PremioGanha DECIMAL(12,2);

    DECLARE curGanhas CURSOR LOCAL FAST_FORWARD FOR
        SELECT i.Id, i.UtilizadorId, i.ValorApostado * i.OddMomento
        FROM inserted i
        INNER JOIN deleted d ON i.Id = d.Id
        WHERE i.EstadoAposta = 2      -- Novo estado: Ganha
          AND d.EstadoAposta = 1;     -- Estado anterior: Pendente

    OPEN curGanhas;
    FETCH NEXT FROM curGanhas INTO @ApostaIdGanha, @UtilizadorIdGanha, @PremioGanha;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        -- Criar transação PG (Pagamento de Prémio)
        INSERT INTO [Pagamentos].[dbo].[Transacao] 
            (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
        VALUES (@ApostaIdGanha, @UtilizadorIdGanha, 'PG', @PremioGanha, GETDATE(), 2);

        -- Adicionar prémio ao saldo
        UPDATE [Pagamentos].[dbo].[Saldo_Utilizador]
        SET SaldoAtual = SaldoAtual + @PremioGanha,
            UltimaAtualizacao = GETDATE()
        WHERE UtilizadorId = @UtilizadorIdGanha;

        FETCH NEXT FROM curGanhas INTO @ApostaIdGanha, @UtilizadorIdGanha, @PremioGanha;
    END

    CLOSE curGanhas;
    DEALLOCATE curGanhas;

    -- ========================================
    -- APOSTA ANULADA (4): Reembolsar valor original
    -- Valor = ValorApostado (devolver o que foi debitado)
    -- Criar transação RE + adicionar ao saldo
    -- ========================================
    DECLARE @ApostaIdAnulada INT;
    DECLARE @UtilizadorIdAnulada INT;
    DECLARE @ValorReembolso DECIMAL(12,2);

    DECLARE curAnuladas CURSOR LOCAL FAST_FORWARD FOR
        SELECT i.Id, i.UtilizadorId, i.ValorApostado
        FROM inserted i
        INNER JOIN deleted d ON i.Id = d.Id
        WHERE i.EstadoAposta = 4      -- Novo estado: Anulada
          AND d.EstadoAposta = 1;     -- Estado anterior: Pendente

    OPEN curAnuladas;
    FETCH NEXT FROM curAnuladas INTO @ApostaIdAnulada, @UtilizadorIdAnulada, @ValorReembolso;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        -- Criar transação RE (Reembolso)
        INSERT INTO [Pagamentos].[dbo].[Transacao] 
            (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
        VALUES (@ApostaIdAnulada, @UtilizadorIdAnulada, 'RE', @ValorReembolso, GETDATE(), 2);

        -- Devolver valor ao saldo
        UPDATE [Pagamentos].[dbo].[Saldo_Utilizador]
        SET SaldoAtual = SaldoAtual + @ValorReembolso,
            UltimaAtualizacao = GETDATE()
        WHERE UtilizadorId = @UtilizadorIdAnulada;

        FETCH NEXT FROM curAnuladas INTO @ApostaIdAnulada, @UtilizadorIdAnulada, @ValorReembolso;
    END

    CLOSE curAnuladas;
    DEALLOCATE curAnuladas;

    -- NOTA: Aposta Perdida (3) → nada a fazer. O valor já foi debitado no registo.
END;
GO

PRINT '=== Trigger trg_Aposta_EstadoAlterado criado com sucesso ===';
GO
