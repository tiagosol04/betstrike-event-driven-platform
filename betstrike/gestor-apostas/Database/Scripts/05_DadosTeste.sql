-- ============================================================
-- BETSTRIKE — DADOS DE TESTE BASE
-- Executar DEPOIS de todos os outros scripts.
-- Objetivo: deixar utilizadores, saldo e jogos prontos para testes manuais
-- pela API / Swagger, com consistência financeira.
-- ============================================================

USE Apostas;
GO

DECLARE @NovoId INT;

-- ============================================================
-- 1. Criar utilizadores apenas se ainda não existirem
-- Tiago e João nascem com 150€
-- Ana nasce com 50€
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM Utilizador WHERE Email = 'tiago@betstrike.pt')
BEGIN
    EXEC sp_CriarUtilizador
        @Nome = 'Tiago Silva',
        @Email = 'tiago@betstrike.pt',
        @DataRegisto = '2025-01-01',
        @SaldoInicial = 150.00,
        @NovoId = @NovoId OUTPUT;
END

IF NOT EXISTS (SELECT 1 FROM Utilizador WHERE Email = 'joao@betstrike.pt')
BEGIN
    EXEC sp_CriarUtilizador
        @Nome = 'João Santos',
        @Email = 'joao@betstrike.pt',
        @DataRegisto = '2025-01-01',
        @SaldoInicial = 150.00,
        @NovoId = @NovoId OUTPUT;
END

IF NOT EXISTS (SELECT 1 FROM Utilizador WHERE Email = 'ana@betstrike.pt')
BEGIN
    EXEC sp_CriarUtilizador
        @Nome = 'Ana Costa',
        @Email = 'ana@betstrike.pt',
        @DataRegisto = '2025-01-01',
        @SaldoInicial = 50.00,
        @NovoId = @NovoId OUTPUT;
END

PRINT '=== Utilizadores base garantidos ===';
GO

-- ============================================================
-- 2. Reconciliar saldo caso os utilizadores já existam com valores antigos
-- Se existirem com menos saldo que o esperado, reforça e regista transação DE
-- ============================================================
USE Pagamentos;
GO

DECLARE @UserIdTiago INT, @UserIdJoao INT, @UserIdAna INT;
DECLARE @SaldoTiago DECIMAL(12,2), @SaldoJoao DECIMAL(12,2), @SaldoAna DECIMAL(12,2);
DECLARE @Delta DECIMAL(12,2);

SELECT @UserIdTiago = Id FROM Apostas.dbo.Utilizador WHERE Email = 'tiago@betstrike.pt';
SELECT @UserIdJoao  = Id FROM Apostas.dbo.Utilizador WHERE Email = 'joao@betstrike.pt';
SELECT @UserIdAna   = Id FROM Apostas.dbo.Utilizador WHERE Email = 'ana@betstrike.pt';

SELECT @SaldoTiago = SaldoAtual FROM Saldo_Utilizador WHERE UtilizadorId = @UserIdTiago;
SELECT @SaldoJoao  = SaldoAtual FROM Saldo_Utilizador WHERE UtilizadorId = @UserIdJoao;
SELECT @SaldoAna   = SaldoAtual FROM Saldo_Utilizador WHERE UtilizadorId = @UserIdAna;

-- Tiago -> alvo 150€
IF @UserIdTiago IS NOT NULL AND @SaldoTiago IS NOT NULL AND @SaldoTiago < 150.00
BEGIN
    SET @Delta = 150.00 - @SaldoTiago;

    UPDATE Saldo_Utilizador
    SET SaldoAtual = SaldoAtual + @Delta,
        UltimaAtualizacao = GETDATE()
    WHERE UtilizadorId = @UserIdTiago;

    INSERT INTO Transacao (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
    VALUES (NULL, @UserIdTiago, 'DE', @Delta, GETDATE(), 2);
END

-- João -> alvo 150€
IF @UserIdJoao IS NOT NULL AND @SaldoJoao IS NOT NULL AND @SaldoJoao < 150.00
BEGIN
    SET @Delta = 150.00 - @SaldoJoao;

    UPDATE Saldo_Utilizador
    SET SaldoAtual = SaldoAtual + @Delta,
        UltimaAtualizacao = GETDATE()
    WHERE UtilizadorId = @UserIdJoao;

    INSERT INTO Transacao (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
    VALUES (NULL, @UserIdJoao, 'DE', @Delta, GETDATE(), 2);
END

-- Ana -> alvo 50€
IF @UserIdAna IS NOT NULL AND @SaldoAna IS NOT NULL AND @SaldoAna < 50.00
BEGIN
    SET @Delta = 50.00 - @SaldoAna;

    UPDATE Saldo_Utilizador
    SET SaldoAtual = SaldoAtual + @Delta,
        UltimaAtualizacao = GETDATE()
    WHERE UtilizadorId = @UserIdAna;

    INSERT INTO Transacao (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
    VALUES (NULL, @UserIdAna, 'DE', @Delta, GETDATE(), 2);
END

PRINT '=== Saldos reconciliados com sucesso ===';
GO

USE Apostas;
GO

-- ============================================================
-- 3. Criar jogos de teste apenas se não existirem
-- ============================================================
DECLARE @JogoId INT;

IF NOT EXISTS (SELECT 1 FROM Jogo WHERE CodigoJogo = 'FUT-2025-0101')
BEGIN
    EXEC sp_InserirJogo
        @CodigoJogo = 'FUT-2025-0101',
        @DataHora = '2025-04-20 15:00',
        @EquipaCasa = 'SL Benfica',
        @EquipaFora = 'FC Porto',
        @Competicao = 'Primeira Liga',
        @Estado = 1,
        @NovoId = @JogoId OUTPUT;
END

IF NOT EXISTS (SELECT 1 FROM Jogo WHERE CodigoJogo = 'FUT-2025-0102')
BEGIN
    EXEC sp_InserirJogo
        @CodigoJogo = 'FUT-2025-0102',
        @DataHora = '2025-04-20 17:30',
        @EquipaCasa = 'Sporting CP',
        @EquipaFora = 'SC Braga',
        @Competicao = 'Primeira Liga',
        @Estado = 1,
        @NovoId = @JogoId OUTPUT;
END

IF NOT EXISTS (SELECT 1 FROM Jogo WHERE CodigoJogo = 'FUT-2025-0103')
BEGIN
    EXEC sp_InserirJogo
        @CodigoJogo = 'FUT-2025-0103',
        @DataHora = '2025-04-20 20:00',
        @EquipaCasa = 'Vitória SC',
        @EquipaFora = 'Gil Vicente',
        @Competicao = 'Primeira Liga',
        @Estado = 1,
        @NovoId = @JogoId OUTPUT;
END

PRINT '=== Seed base da BetStrike carregado com sucesso ===';
GO