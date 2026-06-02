-- ==============================================================
-- BETSTRIKE — MÚLTIPLAS
-- Tabelas e SPs para apostas múltiplas (acumuladores).
-- Não altera tabelas existentes.
-- ==============================================================

USE Apostas;
GO

-- ── Tabela principal ──────────────────────────────────────────

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'MultiplaAposta')
CREATE TABLE MultiplaAposta (
    Id              INT IDENTITY(1,1)  PRIMARY KEY,
    UtilizadorId    INT                NOT NULL,
    ValorApostado   DECIMAL(10,2)      NOT NULL,
    OddCombinada    DECIMAL(14,4)      NOT NULL,
    PremioPotencial DECIMAL(12,2)      NOT NULL,
    Estado          INT                NOT NULL DEFAULT 1,   -- 1=Pendente 2=Ganha 3=Perdida 4=Anulada
    DataHora        DATETIME           NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_MultiplaAposta_Utilizador FOREIGN KEY (UtilizadorId)
        REFERENCES Utilizador(Id),
    CONSTRAINT CK_MultiplaAposta_Valor  CHECK (ValorApostado  > 0),
    CONSTRAINT CK_MultiplaAposta_Odd    CHECK (OddCombinada   > 1.0),
    CONSTRAINT CK_MultiplaAposta_Estado CHECK (Estado BETWEEN 1 AND 4)
);
GO

-- ── Selecções (pernas) da múltipla ────────────────────────────

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'MultiplaSelecao')
CREATE TABLE MultiplaSelecao (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    MultiplaId  INT          NOT NULL,
    JogoId      INT          NOT NULL,
    CodigoJogo  VARCHAR(20)  NOT NULL,
    TipoAposta  CHAR(1)      NOT NULL,
    OddMomento  DECIMAL(6,2) NOT NULL,
    -- NULL=Pendente  1=Ganha  0=Perdida  2=Anulada(jogo cancelado)
    Resultado   INT          NULL,

    CONSTRAINT FK_MultiplaSelecao_Multipla FOREIGN KEY (MultiplaId)
        REFERENCES MultiplaAposta(Id) ON DELETE CASCADE,
    CONSTRAINT FK_MultiplaSelecao_Jogo FOREIGN KEY (JogoId)
        REFERENCES Jogo(Id),
    CONSTRAINT CK_MultiplaSelecao_Tipo  CHECK (TipoAposta IN ('1','X','2')),
    CONSTRAINT CK_MultiplaSelecao_Odd   CHECK (OddMomento > 1.0)
);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_MultiplaSelecao_MultiplaId')
    CREATE INDEX IX_MultiplaSelecao_MultiplaId ON MultiplaSelecao(MultiplaId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_MultiplaSelecao_CodigoJogo')
    CREATE INDEX IX_MultiplaSelecao_CodigoJogo ON MultiplaSelecao(CodigoJogo);
GO

-- ── SP: sp_InserirMultipla ─────────────────────────────────────
-- Insere a cabeça da múltipla e debita o saldo.
-- As selecções são inseridas em separado pelo código C#.

CREATE OR ALTER PROCEDURE sp_InserirMultipla
    @UtilizadorId   INT,
    @ValorApostado  DECIMAL(10,2),
    @OddCombinada   DECIMAL(14,4),
    @PremioPotencial DECIMAL(12,2),
    @DataHora       DATETIME,
    @NovoId         INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    BEGIN TRY
        -- Validar saldo
        DECLARE @Saldo DECIMAL(12,2);
        SELECT @Saldo = SaldoAtual
        FROM [Pagamentos].[dbo].[Saldo_Utilizador]
        WHERE UtilizadorId = @UtilizadorId;

        IF @Saldo IS NULL
            THROW 50010, 'Utilizador sem saldo no sistema de pagamentos.', 1;

        IF @Saldo < @ValorApostado
            THROW 50011, 'Saldo insuficiente.', 1;

        -- Inserir cabeça
        INSERT INTO MultiplaAposta (UtilizadorId, ValorApostado, OddCombinada, PremioPotencial, Estado, DataHora)
        VALUES (@UtilizadorId, @ValorApostado, @OddCombinada, @PremioPotencial, 1, @DataHora);

        SET @NovoId = SCOPE_IDENTITY();

        -- Debitar saldo
        UPDATE [Pagamentos].[dbo].[Saldo_Utilizador]
        SET SaldoAtual = SaldoAtual - @ValorApostado,
            UltimaAtualizacao = GETDATE()
        WHERE UtilizadorId = @UtilizadorId;

        -- Transação AP (ApostaId=NULL — não há Aposta individual)
        INSERT INTO [Pagamentos].[dbo].[Transacao]
            (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
        VALUES (NULL, @UtilizadorId, 'AP', @ValorApostado, GETDATE(), 2);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- ── SP: sp_InserirMultiplaSelecao ──────────────────────────────

CREATE OR ALTER PROCEDURE sp_InserirMultiplaSelecao
    @MultiplaId INT,
    @JogoId     INT,
    @CodigoJogo VARCHAR(20),
    @TipoAposta CHAR(1),
    @OddMomento DECIMAL(6,2),
    @NovoId     INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO MultiplaSelecao (MultiplaId, JogoId, CodigoJogo, TipoAposta, OddMomento, Resultado)
    VALUES (@MultiplaId, @JogoId, @CodigoJogo, @TipoAposta, @OddMomento, NULL);
    SET @NovoId = SCOPE_IDENTITY();
END;
GO

-- ── SP: sp_ConsultarMultiplas ──────────────────────────────────

CREATE OR ALTER PROCEDURE sp_ConsultarMultiplas
    @UtilizadorId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        m.Id, m.UtilizadorId, m.ValorApostado, m.OddCombinada,
        m.PremioPotencial, m.Estado, m.DataHora,
        s.Id AS SelecaoId, s.JogoId, s.CodigoJogo,
        s.TipoAposta, s.OddMomento, s.Resultado
    FROM MultiplaAposta m
    INNER JOIN MultiplaSelecao s ON s.MultiplaId = m.Id
    WHERE (@UtilizadorId IS NULL OR m.UtilizadorId = @UtilizadorId)
    ORDER BY m.DataHora DESC, m.Id DESC, s.Id;
END;
GO

-- ── SP: sp_AtualizarResultadoSelecao ──────────────────────────
-- Chamada pelo C# após resolução de cada jogo.

CREATE OR ALTER PROCEDURE sp_AtualizarResultadoSelecao
    @CodigoJogo VARCHAR(20),
    @Resultado  INT    -- 1=Ganha 0=Perdida 2=Anulada
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE MultiplaSelecao
    SET Resultado = @Resultado
    WHERE CodigoJogo = @CodigoJogo AND Resultado IS NULL;
END;
GO

-- ── SP: sp_ResolverMultipla ───────────────────────────────────
-- Lê o estado de todas as selecções de uma multipla e
-- actualiza o estado final + pagamentos se necessário.

CREATE OR ALTER PROCEDURE sp_ResolverMultipla
    @MultiplaId INT
AS
BEGIN
    SET NOCOUNT ON;

    -- Só processar se ainda estiver pendente
    DECLARE @EstadoActual INT;
    SELECT @EstadoActual = Estado FROM MultiplaAposta WHERE Id = @MultiplaId;
    IF @EstadoActual <> 1 RETURN;

    -- Contagens das selecções
    DECLARE @Total    INT, @Pendentes INT, @Perdidas INT, @Anuladas INT, @Ganhas INT;
    SELECT
        @Total    = COUNT(*),
        @Pendentes= SUM(CASE WHEN Resultado IS NULL THEN 1 ELSE 0 END),
        @Perdidas = SUM(CASE WHEN Resultado = 0     THEN 1 ELSE 0 END),
        @Anuladas = SUM(CASE WHEN Resultado = 2     THEN 1 ELSE 0 END),
        @Ganhas   = SUM(CASE WHEN Resultado = 1     THEN 1 ELSE 0 END)
    FROM MultiplaSelecao WHERE MultiplaId = @MultiplaId;

    -- Ainda há selecções pendentes: não resolver ainda
    IF @Pendentes > 0 RETURN;

    DECLARE @UtilizadorId   INT;
    DECLARE @ValorApostado  DECIMAL(10,2);
    DECLARE @PremioPotencial DECIMAL(12,2);
    SELECT @UtilizadorId = UtilizadorId,
           @ValorApostado = ValorApostado,
           @PremioPotencial = PremioPotencial
    FROM MultiplaAposta WHERE Id = @MultiplaId;

    -- Alguma perdida → Múltipla Perdida (nada a pagar)
    IF @Perdidas > 0
    BEGIN
        UPDATE MultiplaAposta SET Estado = 3 WHERE Id = @MultiplaId;  -- Perdida
        RETURN;
    END

    -- Alguma anulada (mas nenhuma perdida) → Múltipla Anulada → reembolso
    IF @Anuladas > 0
    BEGIN
        UPDATE MultiplaAposta SET Estado = 4 WHERE Id = @MultiplaId;  -- Anulada

        UPDATE [Pagamentos].[dbo].[Saldo_Utilizador]
        SET SaldoAtual = SaldoAtual + @ValorApostado, UltimaAtualizacao = GETDATE()
        WHERE UtilizadorId = @UtilizadorId;

        INSERT INTO [Pagamentos].[dbo].[Transacao]
            (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
        VALUES (NULL, @UtilizadorId, 'RE', @ValorApostado, GETDATE(), 2);
        RETURN;
    END

    -- Todas ganhas → Múltipla Ganha → pagar prémio
    IF @Ganhas = @Total
    BEGIN
        UPDATE MultiplaAposta SET Estado = 2 WHERE Id = @MultiplaId;  -- Ganha

        UPDATE [Pagamentos].[dbo].[Saldo_Utilizador]
        SET SaldoAtual = SaldoAtual + @PremioPotencial, UltimaAtualizacao = GETDATE()
        WHERE UtilizadorId = @UtilizadorId;

        INSERT INTO [Pagamentos].[dbo].[Transacao]
            (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
        VALUES (NULL, @UtilizadorId, 'PG', @PremioPotencial, GETDATE(), 2);
        RETURN;
    END
END;
GO

PRINT '=== Múltiplas: tabelas e SPs criadas com sucesso ===';
GO
