-- ==============================================================
-- BETSTRIKE — LIMPEZA DE JORNADAS ANTIGAS
-- ==============================================================
-- ATENÇÃO: NÃO EXECUTAR SEM REVISÃO MANUAL
--
-- Este script elimina jogos, apostas e transações de jornadas
-- antigas, preservando apenas a jornada ativa (mais recente).
--
-- Estrutura de dependências (ordem obrigatória):
--   1. Pagamentos.dbo.Transacao  → NULLar ApostaId (sem FK formal)
--   2. Apostas.dbo.Aposta         → DELETE (FK para Jogo, sem CASCADE)
--   3. Apostas.dbo.Jogo           → DELETE (Resultado elimina em CASCADE)
--
-- Pré-requisitos:
--   - As duas BDs (Apostas e Pagamentos) devem estar no mesmo servidor
--   - Executar em ambiente de teste ou com backup prévio
-- ==============================================================


-- ── PASSO 1: Identificar todas as jornadas existentes ─────────
-- Executa isto primeiro para saber qual preservar.

USE Apostas;
GO

SELECT
    SUBSTRING(CodigoJogo, 5, 4)                        AS Ano,
    CAST(SUBSTRING(CodigoJogo, 10, 2) AS INT)          AS Numero,
    CONCAT(
        SUBSTRING(CodigoJogo, 5, 4), '/',
        CAST(CAST(SUBSTRING(CodigoJogo, 5, 4) AS INT) + 1 AS VARCHAR)
    )                                                  AS Epoca,
    COUNT(*)                                           AS TotalJogos,
    SUM(CASE WHEN Estado IN (1,2) THEN 1 ELSE 0 END)  AS JogosAtivos,
    SUM(CASE WHEN Estado = 3 THEN 1 ELSE 0 END)        AS Finalizados,
    SUM(CASE WHEN Estado = 4 THEN 1 ELSE 0 END)        AS Cancelados
FROM Jogo
WHERE CodigoJogo LIKE 'FUT-%'
  AND LEN(CodigoJogo) >= 12
GROUP BY
    SUBSTRING(CodigoJogo, 5, 4),
    CAST(SUBSTRING(CodigoJogo, 10, 2) AS INT)
ORDER BY Ano DESC, Numero DESC;

-- >> Identifica a jornada a PRESERVAR (maior Ano + Numero com JogosAtivos > 0
--    ou, se nenhuma ativa, a maior por Ano + Numero).
-- >> Preenche @AnoAtivo e @NumeroAtivo em baixo antes de prosseguir.


-- ── PASSO 2: Pré-visualizar o que será eliminado ─────────────
-- Ajusta as variáveis antes de executar este bloco.

DECLARE @AnoAtivo    CHAR(4) = '2025';  -- << AJUSTAR após Passo 1
DECLARE @NumeroAtivo INT     = 1;       -- << AJUSTAR após Passo 1

-- Prefixo que identifica os jogos da jornada ativa
-- Formato: FUT-AAAA-JJ  (ex: FUT-2025-01)
DECLARE @PrefixoAtivo VARCHAR(12) =
    CONCAT('FUT-', @AnoAtivo, '-', RIGHT('0' + CAST(@NumeroAtivo AS VARCHAR), 2));

PRINT CONCAT('Jornada a preservar: ', @PrefixoAtivo, '%');

-- Jogos que serão eliminados
SELECT Id, CodigoJogo, Estado, EquipaCasa, EquipaFora, DataHora
FROM Jogo
WHERE CodigoJogo NOT LIKE CONCAT(@PrefixoAtivo, '%')
ORDER BY CodigoJogo;

-- Apostas que serão eliminadas
SELECT A.Id AS ApostaId, J.CodigoJogo, A.UtilizadorId,
       A.TipoAposta, A.ValorApostado, A.EstadoAposta
FROM Aposta A
INNER JOIN Jogo J ON J.Id = A.JogoId
WHERE J.CodigoJogo NOT LIKE CONCAT(@PrefixoAtivo, '%')
ORDER BY J.CodigoJogo, A.Id;

-- Transações em Pagamentos afetadas
SELECT T.Id, T.ApostaId, T.TipoTransacao, T.Valor, T.UtilizadorId
FROM [Pagamentos].[dbo].[Transacao] T
INNER JOIN Aposta A ON A.Id = T.ApostaId
INNER JOIN Jogo J ON J.Id = A.JogoId
WHERE J.CodigoJogo NOT LIKE CONCAT(@PrefixoAtivo, '%')
ORDER BY T.Id;


-- ── PASSO 3: LIMPEZA (descomentar após confirmar Passos 1 e 2) ──
-- Toda a limpeza corre dentro de uma transação explícita.
-- Em caso de erro, faz ROLLBACK automático.

/*
BEGIN TRANSACTION;
BEGIN TRY

    DECLARE @AnoAtivo    CHAR(4) = '2025';  -- << AJUSTAR
    DECLARE @NumeroAtivo INT     = 1;       -- << AJUSTAR
    DECLARE @PrefixoAtivo VARCHAR(12) =
        CONCAT('FUT-', @AnoAtivo, '-', RIGHT('0' + CAST(@NumeroAtivo AS VARCHAR), 2));

    -- ── 3a. Pagamentos: anular referência às apostas a eliminar ──
    -- (ApostaId é nullable e não tem FK formal — basta NULLar)
    UPDATE [Pagamentos].[dbo].[Transacao]
    SET ApostaId = NULL
    WHERE ApostaId IN (
        SELECT A.Id
        FROM Apostas.dbo.Aposta A
        INNER JOIN Apostas.dbo.Jogo J ON J.Id = A.JogoId
        WHERE J.CodigoJogo NOT LIKE CONCAT(@PrefixoAtivo, '%')
    );

    PRINT CONCAT('Transações desassociadas: ', @@ROWCOUNT);

    -- ── 3b. Apostas: eliminar apostas dos jogos antigos ──────────
    -- (FK para Jogo sem CASCADE — deve ser eliminada antes do Jogo)
    DELETE FROM Apostas.dbo.Aposta
    WHERE JogoId IN (
        SELECT Id FROM Apostas.dbo.Jogo
        WHERE CodigoJogo NOT LIKE CONCAT(@PrefixoAtivo, '%')
    );

    PRINT CONCAT('Apostas eliminadas: ', @@ROWCOUNT);

    -- ── 3c. Jogos: eliminar jogos antigos ────────────────────────
    -- (Resultado elimina automaticamente por CASCADE)
    DELETE FROM Apostas.dbo.Jogo
    WHERE CodigoJogo NOT LIKE CONCAT(@PrefixoAtivo, '%');

    PRINT CONCAT('Jogos eliminados: ', @@ROWCOUNT);

    COMMIT TRANSACTION;
    PRINT '=== Limpeza concluída com sucesso ===';

END TRY
BEGIN CATCH
    ROLLBACK TRANSACTION;
    PRINT '=== ERRO — rollback efetuado ===';
    PRINT ERROR_MESSAGE();
    THROW;
END CATCH;
*/

-- Fim do script
