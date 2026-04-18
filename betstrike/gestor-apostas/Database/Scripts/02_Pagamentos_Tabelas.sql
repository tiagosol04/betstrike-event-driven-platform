-- ============================================================
-- BETSTRIKE — BD PAGAMENTOS
-- Sistema independente de gestão financeira
-- ============================================================

IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'Pagamentos')
    CREATE DATABASE Pagamentos;
GO

USE Pagamentos;
GO

-- ============================================================
-- TABELA: Saldo_Utilizador
-- Saldo atual de cada utilizador. Nunca pode ser negativo.
-- Criado automaticamente quando um utilizador se regista (50€ iniciais).
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Saldo_Utilizador')
CREATE TABLE Saldo_Utilizador (
    Id                  INT IDENTITY(1,1) PRIMARY KEY,
    UtilizadorId        INT             NOT NULL,
    SaldoAtual          DECIMAL(12,2)   NOT NULL DEFAULT 0.00,
    UltimaAtualizacao   DATETIME        NOT NULL DEFAULT GETDATE(),

    CONSTRAINT UQ_SaldoUtilizador_UtilizadorId UNIQUE (UtilizadorId),
    CONSTRAINT CK_SaldoUtilizador_SaldoAtual CHECK (SaldoAtual >= 0)
);
GO

-- ============================================================
-- TABELA: Transacao
-- Regista todas as movimentações financeiras.
-- Tipos: AP (Débito Aposta), PG (Pagamento Prémio), RE (Reembolso),
--        DE (Depósito), LV (Levantamento)
-- EstadoTransacao: 1=Pendente, 2=Processada, 3=Falhada, 4=Reembolsada
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Transacao')
CREATE TABLE Transacao (
    Id                  INT IDENTITY(1,1) PRIMARY KEY,
    ApostaId            INT             NULL,       -- NULL para depósitos/levantamentos
    UtilizadorId        INT             NOT NULL,
    TipoTransacao       VARCHAR(2)      NOT NULL,
    Valor               DECIMAL(12,2)   NOT NULL,
    DataHora            DATETIME        NOT NULL DEFAULT GETDATE(),
    EstadoTransacao     INT             NOT NULL DEFAULT 2, -- Processada por defeito

    CONSTRAINT CK_Transacao_Tipo CHECK (TipoTransacao IN ('AP', 'PG', 'RE', 'DE', 'LV')),
    CONSTRAINT CK_Transacao_Valor CHECK (Valor > 0),
    CONSTRAINT CK_Transacao_Estado CHECK (EstadoTransacao BETWEEN 1 AND 4)
);
GO

CREATE INDEX IX_Transacao_UtilizadorId ON Transacao(UtilizadorId);
CREATE INDEX IX_Transacao_ApostaId ON Transacao(ApostaId);
GO

-- ============================================================
-- SP: sp_ObterSaldoUtilizador
-- Devolve o saldo atual de um utilizador.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ObterSaldoUtilizador
    @UtilizadorId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT SaldoAtual FROM Saldo_Utilizador WHERE UtilizadorId = @UtilizadorId;
END;
GO

-- ============================================================
-- SP: sp_DepositarDinheiro
-- Para testes: deposita dinheiro fictício na conta de um utilizador.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_DepositarDinheiro
    @UtilizadorId INT,
    @Valor DECIMAL(12,2)
AS
BEGIN
    SET NOCOUNT ON;
    
    IF @Valor <= 0
    BEGIN
        RAISERROR('O valor do depósito deve ser maior que zero.', 16, 1);
        RETURN;
    END

    -- Atualizar saldo
    UPDATE Saldo_Utilizador 
    SET SaldoAtual = SaldoAtual + @Valor,
        UltimaAtualizacao = GETDATE()
    WHERE UtilizadorId = @UtilizadorId;

    IF @@ROWCOUNT = 0
    BEGIN
        RAISERROR('Utilizador não encontrado no sistema de pagamentos.', 16, 1);
        RETURN;
    END

    -- Registar transação DE
    INSERT INTO Transacao (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
    VALUES (NULL, @UtilizadorId, 'DE', @Valor, GETDATE(), 2);
END;
GO

PRINT '=== BD Pagamentos: Tabelas e SPs criadas com sucesso ===';
GO
