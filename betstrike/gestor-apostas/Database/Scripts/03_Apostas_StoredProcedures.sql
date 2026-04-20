-- ============================================================
-- BETSTRIKE — BD APOSTAS — STORED PROCEDURES
-- Todo o acesso a dados é feito exclusivamente por aqui.
-- ============================================================

USE Apostas;
GO

-- ============================================================
-- SP: sp_InserirJogo
-- Insere um novo jogo. Rejeita se CodigoJogo já existir.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_InserirJogo
    @CodigoJogo     VARCHAR(20),
    @DataHora       DATETIME,
    @EquipaCasa     NVARCHAR(100),
    @EquipaFora     NVARCHAR(100),
    @Competicao     NVARCHAR(100),
    @Estado         INT,
    @NovoId         INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    -- Validar unicidade do código
    IF EXISTS (SELECT 1 FROM Jogo WHERE CodigoJogo = @CodigoJogo)
    BEGIN
        RAISERROR('Já existe um jogo com o código "%s".', 16, 1, @CodigoJogo);
        RETURN;
    END

    INSERT INTO Jogo (CodigoJogo, DataHora, EquipaCasa, EquipaFora, Competicao, Estado)
    VALUES (@CodigoJogo, @DataHora, @EquipaCasa, @EquipaFora, @Competicao, @Estado);

    SET @NovoId = SCOPE_IDENTITY();
END;
GO

-- ============================================================
-- SP: sp_ObterJogoPorId
-- Devolve jogo por ID interno.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ObterJogoPorId
    @JogoId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        Id, CodigoJogo, DataHora, EquipaCasa, EquipaFora, Competicao, Estado
    FROM Jogo
    WHERE Id = @JogoId;
END;
GO

-- ============================================================
-- SP: sp_ObterJogoPorCodigo
-- Devolve jogo com nº apostas pendentes e volume total apostado.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ObterJogoPorCodigo
    @CodigoJogo VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        j.Id,
        j.CodigoJogo,
        j.DataHora,
        j.EquipaCasa,
        j.EquipaFora,
        j.Competicao,
        j.Estado,
        ISNULL((SELECT COUNT(*) FROM Aposta a WHERE a.JogoId = j.Id AND a.EstadoAposta = 1), 0) AS NumeroApostasPendentes,
        ISNULL((SELECT SUM(a.ValorApostado) FROM Aposta a WHERE a.JogoId = j.Id), 0) AS VolumeTotalApostado
    FROM Jogo j
    WHERE j.CodigoJogo = @CodigoJogo;
END;
GO

-- ============================================================
-- SP: sp_ResolverApostasJogo
-- Resolve TODAS as apostas pendentes de um jogo.
-- Se Finalizado: compara resultado com tipo → Ganha(2)/Perdida(3)
-- Se Cancelado/Adiado: marca todas como Anulada(4) → Trigger faz reembolso
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ResolverApostasJogo
    @CodigoJogo VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @JogoId INT;
    DECLARE @EstadoJogo INT;
    DECLARE @GolosCasa INT;
    DECLARE @GolosFora INT;

    -- Buscar jogo e estado
    SELECT @JogoId = Id, @EstadoJogo = Estado
    FROM Jogo WHERE CodigoJogo = @CodigoJogo;

    IF @JogoId IS NULL
    BEGIN
        RAISERROR('Jogo não encontrado.', 16, 1);
        RETURN;
    END

    -- Se Cancelado(4) ou Adiado(5) → anular todas as apostas pendentes
    IF @EstadoJogo IN (4, 5)
    BEGIN
        UPDATE Aposta 
        SET EstadoAposta = 4  -- Anulada → Trigger faz reembolso
        WHERE JogoId = @JogoId AND EstadoAposta = 1;
        RETURN;
    END

    -- Se Finalizado(3) → resolver com base no resultado
    IF @EstadoJogo = 3
    BEGIN
        -- Buscar resultado
        SELECT @GolosCasa = GolosCasa, @GolosFora = GolosFora
        FROM Resultado WHERE JogoId = @JogoId;

        -- Se não há resultado, inserir 0-0 como "desconhecido"
        IF @GolosCasa IS NULL
        BEGIN
            INSERT INTO Resultado (JogoId, GolosCasa, GolosFora, UltimaAtualizacao)
            VALUES (@JogoId, 0, 0, GETDATE());
            SET @GolosCasa = 0;
            SET @GolosFora = 0;
        END

        -- Tipo "1" (Vitória Casa): ganha se GolosCasa > GolosFora
        UPDATE Aposta SET EstadoAposta = 2  -- Ganha
        WHERE JogoId = @JogoId AND EstadoAposta = 1 
          AND TipoAposta = '1' AND @GolosCasa > @GolosFora;

        UPDATE Aposta SET EstadoAposta = 3  -- Perdida
        WHERE JogoId = @JogoId AND EstadoAposta = 1 
          AND TipoAposta = '1' AND @GolosCasa <= @GolosFora;

        -- Tipo "X" (Empate): ganha se GolosCasa = GolosFora
        UPDATE Aposta SET EstadoAposta = 2  -- Ganha
        WHERE JogoId = @JogoId AND EstadoAposta = 1 
          AND TipoAposta = 'X' AND @GolosCasa = @GolosFora;

        UPDATE Aposta SET EstadoAposta = 3  -- Perdida
        WHERE JogoId = @JogoId AND EstadoAposta = 1 
          AND TipoAposta = 'X' AND @GolosCasa <> @GolosFora;

        -- Tipo "2" (Vitória Fora): ganha se GolosFora > GolosCasa
        UPDATE Aposta SET EstadoAposta = 2  -- Ganha
        WHERE JogoId = @JogoId AND EstadoAposta = 1 
          AND TipoAposta = '2' AND @GolosFora > @GolosCasa;

        UPDATE Aposta SET EstadoAposta = 3  -- Perdida
        WHERE JogoId = @JogoId AND EstadoAposta = 1 
          AND TipoAposta = '2' AND @GolosFora <= @GolosCasa;
    END
END;
GO

-- ============================================================
-- SP: sp_AtualizarEstadoResultadoJogo
-- Atualiza estado e/ou marcador de um jogo.
-- A validação de transição de estado é feita na camada Application,
-- mas reforçamos aqui as regras críticas.
-- ORDEM: 1) estado  2) resultado/golos  3) resolver apostas
-- ============================================================
CREATE OR ALTER PROCEDURE sp_AtualizarEstadoResultadoJogo
    @CodigoJogo     VARCHAR(20),
    @NovoEstado     INT,
    @GolosCasa      INT = NULL,
    @GolosFora      INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @JogoId INT;
    DECLARE @EstadoAtual INT;

    -- Buscar jogo
    SELECT @JogoId = Id, @EstadoAtual = Estado
    FROM Jogo WHERE CodigoJogo = @CodigoJogo;

    IF @JogoId IS NULL
    BEGIN
        RAISERROR('Jogo "%s" não encontrado.', 16, 1, @CodigoJogo);
        RETURN;
    END

    -- Reforçar: estados terminais não podem mudar
    IF @EstadoAtual IN (4, 5)
    BEGIN
        RAISERROR('O jogo está num estado terminal e não pode ser alterado.', 16, 1);
        RETURN;
    END

    -- Finalizado não pode voltar atrás nem ser alterado
    IF @EstadoAtual = 3
    BEGIN
        RAISERROR('Um jogo finalizado não pode ser alterado.', 16, 1);
        RETURN;
    END

    -- 1) Atualizar estado
    UPDATE Jogo SET Estado = @NovoEstado WHERE Id = @JogoId;

    -- 2) Se transitou para Finalizado (3), inserir/atualizar resultado PRIMEIRO
    IF @NovoEstado = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Resultado WHERE JogoId = @JogoId)
        BEGIN
            INSERT INTO Resultado (JogoId, GolosCasa, GolosFora, UltimaAtualizacao)
            VALUES (@JogoId, ISNULL(@GolosCasa, 0), ISNULL(@GolosFora, 0), GETDATE());
        END
        ELSE
        BEGIN
            UPDATE Resultado 
            SET GolosCasa = ISNULL(@GolosCasa, GolosCasa),
                GolosFora = ISNULL(@GolosFora, GolosFora),
                UltimaAtualizacao = GETDATE()
            WHERE JogoId = @JogoId;
        END
    END

    -- Se em curso e golos fornecidos, atualizar resultado parcial
    IF @NovoEstado = 2 AND (@GolosCasa IS NOT NULL OR @GolosFora IS NOT NULL)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Resultado WHERE JogoId = @JogoId)
        BEGIN
            INSERT INTO Resultado (JogoId, GolosCasa, GolosFora, UltimaAtualizacao)
            VALUES (@JogoId, ISNULL(@GolosCasa, 0), ISNULL(@GolosFora, 0), GETDATE());
        END
        ELSE
        BEGIN
            UPDATE Resultado 
            SET GolosCasa = ISNULL(@GolosCasa, GolosCasa),
                GolosFora = ISNULL(@GolosFora, GolosFora),
                UltimaAtualizacao = GETDATE()
            WHERE JogoId = @JogoId;
        END
    END

    -- 3) Resolver apostas DEPOIS do resultado estar persistido
    IF @NovoEstado IN (3, 4, 5)
    BEGIN
        EXEC sp_ResolverApostasJogo @CodigoJogo;
    END
END;
GO

-- ============================================================
-- SP: sp_ConsultarJogos
-- Lista jogos com filtros opcionais por data, estado e competição.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ConsultarJogos
    @Data           DATE = NULL,
    @Estado         INT = NULL,
    @Competicao     NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        Id, CodigoJogo, DataHora, EquipaCasa, EquipaFora, Competicao, Estado
    FROM Jogo
    WHERE (@Data IS NULL OR CAST(DataHora AS DATE) = @Data)
      AND (@Estado IS NULL OR Estado = @Estado)
      AND (@Competicao IS NULL OR Competicao = @Competicao)
    ORDER BY DataHora DESC;
END;
GO

-- ============================================================
-- SP: sp_RemoverJogo
-- Remove um jogo. Só permitido se Agendado e sem apostas.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_RemoverJogo
    @CodigoJogo VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @JogoId INT;
    DECLARE @Estado INT;

    SELECT @JogoId = Id, @Estado = Estado FROM Jogo WHERE CodigoJogo = @CodigoJogo;

    IF @JogoId IS NULL
    BEGIN
        RAISERROR('Jogo "%s" não encontrado.', 16, 1, @CodigoJogo);
        RETURN;
    END

    IF @Estado <> 1
    BEGIN
        RAISERROR('Só é possível remover jogos no estado Agendado.', 16, 1);
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM Aposta WHERE JogoId = @JogoId)
    BEGIN
        RAISERROR('Não é possível remover jogos com apostas associadas.', 16, 1);
        RETURN;
    END

    DELETE FROM Jogo WHERE Id = @JogoId;
END;
GO

-- ============================================================
-- SP: sp_InserirAposta
-- Regista uma nova aposta e debita o saldo do utilizador.
-- Cria transação AP na BD Pagamentos.
-- NOTA: Requer que as duas BDs estejam no mesmo servidor SQL.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_InserirAposta
    @JogoId         INT,
    @UtilizadorId   INT,
    @TipoAposta     CHAR(1),
    @ValorApostado  DECIMAL(10,2),
    @OddMomento     DECIMAL(6,2),
    @DataHora       DATETIME,
    @NovoId         INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;

    BEGIN TRY
        -- Validar estado do jogo
        DECLARE @EstadoJogo INT;
        SELECT @EstadoJogo = Estado FROM Jogo WHERE Id = @JogoId;

        IF @EstadoJogo IS NULL
        BEGIN
            RAISERROR('Jogo não encontrado.', 16, 1);
            RETURN;
        END

        IF @EstadoJogo IN (3, 4, 5)
        BEGIN
            RAISERROR('Não é permitido apostar em jogos finalizados, cancelados ou adiados.', 16, 1);
            RETURN;
        END

        -- Validar saldo (cross-database)
        DECLARE @SaldoAtual DECIMAL(12,2);
        SELECT @SaldoAtual = SaldoAtual 
        FROM [Pagamentos].[dbo].[Saldo_Utilizador] 
        WHERE UtilizadorId = @UtilizadorId;

        IF @SaldoAtual IS NULL
        BEGIN
            RAISERROR('Utilizador sem saldo no sistema de pagamentos.', 16, 1);
            RETURN;
        END

        IF @SaldoAtual < @ValorApostado
        BEGIN
            RAISERROR('Saldo insuficiente.', 16, 1);
            RETURN;
        END

        -- Inserir aposta
        INSERT INTO Aposta (JogoId, UtilizadorId, TipoAposta, ValorApostado, OddMomento, EstadoAposta, DataHora)
        VALUES (@JogoId, @UtilizadorId, @TipoAposta, @ValorApostado, @OddMomento, 1, @DataHora);

        SET @NovoId = SCOPE_IDENTITY();

        -- Debitar saldo (cross-database)
        UPDATE [Pagamentos].[dbo].[Saldo_Utilizador]
        SET SaldoAtual = SaldoAtual - @ValorApostado,
            UltimaAtualizacao = GETDATE()
        WHERE UtilizadorId = @UtilizadorId;

        -- Registar transação AP (cross-database)
        INSERT INTO [Pagamentos].[dbo].[Transacao] 
            (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
        VALUES (@NovoId, @UtilizadorId, 'AP', @ValorApostado, GETDATE(), 2);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- ============================================================
-- SP: sp_CancelarAposta
-- Cancela uma aposta pendente. Valida estado do jogo (Agendado).
-- Muda estado para Anulada (4), o Trigger trata do reembolso.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_CancelarAposta
    @ApostaId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @EstadoAposta INT;
    DECLARE @JogoId INT;
    DECLARE @EstadoJogo INT;

    SELECT @EstadoAposta = EstadoAposta, @JogoId = JogoId
    FROM Aposta WHERE Id = @ApostaId;

    IF @EstadoAposta IS NULL
    BEGIN
        RAISERROR('Aposta não encontrada.', 16, 1);
        RETURN;
    END

    IF @EstadoAposta <> 1
    BEGIN
        RAISERROR('Só é possível cancelar apostas pendentes.', 16, 1);
        RETURN;
    END

    SELECT @EstadoJogo = Estado FROM Jogo WHERE Id = @JogoId;

    IF @EstadoJogo <> 1
    BEGIN
        RAISERROR('Só é possível cancelar apostas de jogos no estado Agendado.', 16, 1);
        RETURN;
    END

    -- Mudar para Anulada → o Trigger faz o reembolso automaticamente
    UPDATE Aposta SET EstadoAposta = 4 WHERE Id = @ApostaId;
END;
GO

-- ============================================================
-- SP: sp_ObterApostaPorId
-- Devolve detalhes de uma aposta.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ObterApostaPorId
    @ApostaId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        a.Id,
        a.JogoId,
        j.CodigoJogo,
        a.UtilizadorId,
        a.TipoAposta,
        a.ValorApostado,
        a.OddMomento,
        a.EstadoAposta,
        a.DataHora
    FROM Aposta a
    INNER JOIN Jogo j ON a.JogoId = j.Id
    WHERE a.Id = @ApostaId;
END;
GO
-- ============================================================
-- SP: sp_ConsultarApostas
-- Lista apostas com filtros opcionais.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ConsultarApostas
    @UtilizadorId   INT = NULL,
    @CodigoJogo     VARCHAR(20) = NULL,
    @Estado         INT = NULL,
    @DataInicio     DATETIME = NULL,
    @DataFim        DATETIME = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        a.Id,
        a.JogoId,
        j.CodigoJogo,
        a.UtilizadorId,
        a.TipoAposta,
        a.ValorApostado,
        a.OddMomento,
        a.EstadoAposta,
        a.DataHora
    FROM Aposta a
    INNER JOIN Jogo j ON a.JogoId = j.Id
    WHERE (@UtilizadorId IS NULL OR a.UtilizadorId = @UtilizadorId)
      AND (@CodigoJogo IS NULL OR j.CodigoJogo = @CodigoJogo)
      AND (@Estado IS NULL OR a.EstadoAposta = @Estado)
      AND (@DataInicio IS NULL OR a.DataHora >= @DataInicio)
      AND (@DataFim IS NULL OR a.DataHora <= @DataFim)
    ORDER BY a.DataHora DESC;
END;
GO

-- ============================================================
-- SP: sp_InserirResultado
-- Insere resultado final (só para jogos Finalizados, máx 1 por jogo).
-- ============================================================
CREATE OR ALTER PROCEDURE sp_InserirResultado
    @JogoId             INT,
    @GolosCasa          INT,
    @GolosFora          INT,
    @UltimaAtualizacao  DATETIME,
    @NovoId             INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    -- Validar estado do jogo
    DECLARE @Estado INT;
    SELECT @Estado = Estado FROM Jogo WHERE Id = @JogoId;

    IF @Estado IS NULL
    BEGIN
        RAISERROR('Jogo não encontrado.', 16, 1);
        RETURN;
    END

    IF @Estado <> 3
    BEGIN
        RAISERROR('Só é possível inserir resultado para jogos Finalizados.', 16, 1);
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM Resultado WHERE JogoId = @JogoId)
    BEGIN
        RAISERROR('O jogo já tem um resultado registado.', 16, 1);
        RETURN;
    END

    INSERT INTO Resultado (JogoId, GolosCasa, GolosFora, UltimaAtualizacao)
    VALUES (@JogoId, @GolosCasa, @GolosFora, @UltimaAtualizacao);

    SET @NovoId = SCOPE_IDENTITY();
END;
GO

-- ============================================================
-- SP: sp_ObterResultadoPorCodigoJogo
-- Devolve o resultado de um jogo pelo código.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ObterResultadoPorCodigoJogo
    @CodigoJogo VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.Id, r.JogoId, r.GolosCasa, r.GolosFora, r.UltimaAtualizacao
    FROM Resultado r
    INNER JOIN Jogo j ON r.JogoId = j.Id
    WHERE j.CodigoJogo = @CodigoJogo;
END;
GO

-- ============================================================
-- SP: sp_CriarUtilizador
-- Cria utilizador na BD Apostas + saldo na BD Pagamentos (atómico).
-- ============================================================
CREATE OR ALTER PROCEDURE sp_CriarUtilizador
    @Nome           NVARCHAR(100),
    @Email          NVARCHAR(150),
    @DataRegisto    DATETIME,
    @SaldoInicial   DECIMAL(12,2) = 50.00,
    @NovoId         INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;

    BEGIN TRY
        -- Verificar se email já existe
        IF EXISTS (SELECT 1 FROM Utilizador WHERE Email = @Email)
        BEGIN
            THROW 50001, 'Já existe um utilizador com esse email.', 1;
        END

        -- Inserir utilizador na BD Apostas
        INSERT INTO Utilizador (Nome, Email, DataRegisto)
        VALUES (@Nome, @Email, @DataRegisto);

        SET @NovoId = SCOPE_IDENTITY();

        -- Criar saldo na BD Pagamentos (cross-database)
        INSERT INTO [Pagamentos].[dbo].[Saldo_Utilizador] (UtilizadorId, SaldoAtual, UltimaAtualizacao)
        VALUES (@NovoId, @SaldoInicial, GETDATE());

        -- Registar transação DE (depósito de bónus)
        INSERT INTO [Pagamentos].[dbo].[Transacao] 
            (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
        VALUES (NULL, @NovoId, 'DE', @SaldoInicial, GETDATE(), 2);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- ============================================================
-- SP: sp_ObterUtilizadorPorId
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ObterUtilizadorPorId
    @UtilizadorId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Nome, Email, DataRegisto FROM Utilizador WHERE Id = @UtilizadorId;
END;
GO

-- ============================================================
-- SP: sp_ConsultarEstatisticasJogo
-- Estatísticas de um jogo: total apostado, apostas por tipo/estado, margem.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ConsultarEstatisticasJogo
    @CodigoJogo VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @JogoId INT;
    SELECT @JogoId = Id FROM Jogo WHERE CodigoJogo = @CodigoJogo;

    IF @JogoId IS NULL
    BEGIN
        RAISERROR('Jogo não encontrado.', 16, 1);
        RETURN;
    END

    SELECT 
        @CodigoJogo AS CodigoJogo,
        ISNULL(SUM(a.ValorApostado), 0) AS TotalApostado,
        COUNT(*) AS NumeroApostas,
        -- Por tipo
        SUM(CASE WHEN a.TipoAposta = '1' THEN 1 ELSE 0 END) AS ApostasTipo1,
        SUM(CASE WHEN a.TipoAposta = 'X' THEN 1 ELSE 0 END) AS ApostasTipoX,
        SUM(CASE WHEN a.TipoAposta = '2' THEN 1 ELSE 0 END) AS ApostasTipo2,
        -- Por estado
        SUM(CASE WHEN a.EstadoAposta = 1 THEN 1 ELSE 0 END) AS ApostasPendentes,
        SUM(CASE WHEN a.EstadoAposta = 2 THEN 1 ELSE 0 END) AS ApostasGanhas,
        SUM(CASE WHEN a.EstadoAposta = 3 THEN 1 ELSE 0 END) AS ApostasPerdidas,
        SUM(CASE WHEN a.EstadoAposta = 4 THEN 1 ELSE 0 END) AS ApostasAnuladas,
        -- Margem = total apostado - total a pagar (apostas ganhas × odd)
        ISNULL(SUM(a.ValorApostado), 0) - 
            ISNULL(SUM(CASE WHEN a.EstadoAposta = 2 THEN a.ValorApostado * a.OddMomento ELSE 0 END), 0) 
            AS MargemPlataforma
    FROM Aposta a
    WHERE a.JogoId = @JogoId;
END;
GO

-- ============================================================
-- SP: sp_ConsultarEstatisticasCompeticao
-- Estatísticas agregadas por competição.
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ConsultarEstatisticasCompeticao
    @Competicao NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @TotalJogos INT;
    DECLARE @JogosFinalizados INT;

    SELECT @TotalJogos = COUNT(*) FROM Jogo WHERE Competicao = @Competicao;
    SELECT @JogosFinalizados = COUNT(*) FROM Jogo WHERE Competicao = @Competicao AND Estado = 3;

    IF @TotalJogos = 0
    BEGIN
        RAISERROR('Competição não encontrada ou sem jogos.', 16, 1);
        RETURN;
    END

    SELECT 
        @Competicao AS Competicao,
        @TotalJogos AS TotalJogos,
        -- Média de golos por jogo (só jogos finalizados com resultado)
        ISNULL(
            (SELECT CAST(SUM(r.GolosCasa + r.GolosFora) AS DECIMAL(6,2)) / NULLIF(COUNT(*), 0)
             FROM Resultado r
             INNER JOIN Jogo j ON r.JogoId = j.Id
             WHERE j.Competicao = @Competicao AND j.Estado = 3),
        0) AS MediaGolosPorJogo,
        -- Volume total apostado
        ISNULL(
            (SELECT SUM(a.ValorApostado) 
             FROM Aposta a 
             INNER JOIN Jogo j ON a.JogoId = j.Id 
             WHERE j.Competicao = @Competicao),
        0) AS VolumeTotalApostado,
        -- Taxa de vitória por resultado (baseado em jogos finalizados)
        CASE WHEN @JogosFinalizados = 0 THEN 0 ELSE
            CAST((SELECT COUNT(*) FROM Resultado r INNER JOIN Jogo j ON r.JogoId = j.Id 
                  WHERE j.Competicao = @Competicao AND j.Estado = 3 AND r.GolosCasa > r.GolosFora) 
                 AS DECIMAL(6,2)) / @JogosFinalizados * 100
        END AS TaxaVitoriaCasa,
        CASE WHEN @JogosFinalizados = 0 THEN 0 ELSE
            CAST((SELECT COUNT(*) FROM Resultado r INNER JOIN Jogo j ON r.JogoId = j.Id 
                  WHERE j.Competicao = @Competicao AND j.Estado = 3 AND r.GolosCasa = r.GolosFora) 
                 AS DECIMAL(6,2)) / @JogosFinalizados * 100
        END AS TaxaEmpate,
        CASE WHEN @JogosFinalizados = 0 THEN 0 ELSE
            CAST((SELECT COUNT(*) FROM Resultado r INNER JOIN Jogo j ON r.JogoId = j.Id 
                  WHERE j.Competicao = @Competicao AND j.Estado = 3 AND r.GolosFora > r.GolosCasa) 
                 AS DECIMAL(6,2)) / @JogosFinalizados * 100
        END AS TaxaVitoriaFora;
END;
GO

PRINT '=== BD Apostas: Stored Procedures criadas com sucesso ===';
GO  