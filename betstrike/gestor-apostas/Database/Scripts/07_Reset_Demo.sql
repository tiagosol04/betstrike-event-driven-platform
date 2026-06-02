-- ==============================================================
-- BETSTRIKE — RESET COMPLETO PARA DEMO
-- ==============================================================
-- O que faz:
--   1. Apaga transações de aposta/prémio/reembolso (AP, PG, RE)
--   2. Apaga todas as apostas
--   3. Apaga todos os jogos (Resultado elimina em CASCADE)
--   4. (Opcional) Repõe saldo de todos os utilizadores para 50 €
--
-- O que NÃO faz:
--   - Não apaga utilizadores
--   - Não apaga depósitos (tipo DE) nem levantamentos (tipo LV)
--   - Não altera schema, tabelas nem Stored Procedures
--
-- Pré-requisitos:
--   - Ambas as BDs (Apostas e Pagamentos) no mesmo servidor SQL
--   - Executar com o utilizador sa (ou equivalente com permissões
--     de escrita nas duas BDs)
--
-- Como executar no container Docker:
--   docker exec -it betstrike-db /opt/mssql-tools18/bin/sqlcmd \
--     -S localhost -U sa -P "<SA_PASSWORD>" -C \
--     -i /scripts/07_Reset_Demo.sql
-- ==============================================================

PRINT '=== BetStrike — Reset de Demo ===';
PRINT CONCAT('    Iniciado em: ', CONVERT(VARCHAR, GETDATE(), 120));
GO

BEGIN TRANSACTION;
BEGIN TRY

    -- ── 1. Transações de apostas (AP=Débito, PG=Prémio, RE=Reembolso) ──
    -- ApostaId é nullable — apagamos as linhas diretamente.
    -- Depósitos (DE) e levantamentos (LV) são preservados.
    DELETE FROM [Pagamentos].[dbo].[Transacao]
    WHERE TipoTransacao IN ('AP', 'PG', 'RE');

    PRINT CONCAT('  Transações de apostas apagadas : ', @@ROWCOUNT);

    -- ── 2. Apostas ─────────────────────────────────────────────────────
    -- FK para Jogo sem CASCADE → deve ser apagada antes do Jogo.
    DELETE FROM [Apostas].[dbo].[Aposta];

    PRINT CONCAT('  Apostas apagadas               : ', @@ROWCOUNT);

    -- ── 3. Jogos ────────────────────────────────────────────────────────
    -- Resultado tem FK com ON DELETE CASCADE → eliminado automaticamente.
    DELETE FROM [Apostas].[dbo].[Jogo];

    PRINT CONCAT('  Jogos apagados                 : ', @@ROWCOUNT);
    PRINT       '  (Resultados eliminados por CASCADE)';

    COMMIT TRANSACTION;
    PRINT '';
    PRINT '=== Limpeza concluída com sucesso ===';
    PRINT '    Utilizadores e saldos preservados.';

END TRY
BEGIN CATCH
    ROLLBACK TRANSACTION;
    PRINT '=== ERRO — rollback efetuado ===';
    PRINT ERROR_MESSAGE();
    THROW;
END CATCH;
GO

-- ==============================================================
-- OPCIONAL — Repor saldo de todos os utilizadores para 50 €
-- ==============================================================
-- Descomenta este bloco se quiseres começar com saldos limpos.
-- Cria também transações DE para registar a reposição.
--
/*
BEGIN TRANSACTION;
BEGIN TRY

    DECLARE @ValorInicial DECIMAL(12,2) = 50.00;

    UPDATE [Pagamentos].[dbo].[Saldo_Utilizador]
    SET SaldoAtual         = @ValorInicial,
        UltimaAtualizacao  = GETDATE();

    PRINT CONCAT('  Saldos repostos para ', @ValorInicial, ' €: ', @@ROWCOUNT, ' utilizadores');

    -- Registar a reposição como depósito especial
    INSERT INTO [Pagamentos].[dbo].[Transacao]
        (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
    SELECT
        NULL,
        UtilizadorId,
        'DE',
        @ValorInicial,
        GETDATE(),
        2  -- Processada
    FROM [Pagamentos].[dbo].[Saldo_Utilizador];

    PRINT CONCAT('  Transações DE de reposição criadas: ', @@ROWCOUNT);

    COMMIT TRANSACTION;
    PRINT '=== Saldos repostos com sucesso ===';

END TRY
BEGIN CATCH
    ROLLBACK TRANSACTION;
    PRINT '=== ERRO ao repor saldos ===';
    PRINT ERROR_MESSAGE();
    THROW;
END CATCH;
*/
GO

-- ==============================================================
-- VERIFICAÇÃO FINAL
-- ==============================================================
-- Executa para confirmar o estado limpo após o reset.

SELECT
    'Apostas.Jogo'                          AS Tabela,
    COUNT(*)                                AS Registos
FROM [Apostas].[dbo].[Jogo]

UNION ALL

SELECT
    'Apostas.Aposta',
    COUNT(*)
FROM [Apostas].[dbo].[Aposta]

UNION ALL

SELECT
    'Apostas.Resultado',
    COUNT(*)
FROM [Apostas].[dbo].[Resultado]

UNION ALL

SELECT
    'Pagamentos.Transacao (AP/PG/RE)',
    COUNT(*)
FROM [Pagamentos].[dbo].[Transacao]
WHERE TipoTransacao IN ('AP', 'PG', 'RE')

UNION ALL

SELECT
    'Apostas.Utilizador (preservados)',
    COUNT(*)
FROM [Apostas].[dbo].[Utilizador]

UNION ALL

SELECT
    'Pagamentos.Saldo_Utilizador (preservados)',
    COUNT(*)
FROM [Pagamentos].[dbo].[Saldo_Utilizador];
GO
