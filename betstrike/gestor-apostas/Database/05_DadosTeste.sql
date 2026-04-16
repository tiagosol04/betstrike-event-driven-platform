-- ============================================================
-- BETSTRIKE — DADOS DE TESTE
-- Executar DEPOIS de todos os outros scripts.
-- Permite testar o fluxo completo da API.
-- ============================================================

USE Apostas;
GO

-- ============================================================
-- 1. Criar utilizadores de teste
-- (a SP cria automaticamente o saldo de 50€ na BD Pagamentos)
-- ============================================================
DECLARE @UserId1 INT, @UserId2 INT, @UserId3 INT;

EXEC sp_CriarUtilizador @Nome = 'Tiago Silva', @Email = 'tiago@betstrike.pt', 
    @DataRegisto = '2025-01-01', @SaldoInicial = 50.00, @NovoId = @UserId1 OUTPUT;
EXEC sp_CriarUtilizador @Nome = 'João Santos', @Email = 'joao@betstrike.pt', 
    @DataRegisto = '2025-01-01', @SaldoInicial = 50.00, @NovoId = @UserId2 OUTPUT;
EXEC sp_CriarUtilizador @Nome = 'Ana Costa', @Email = 'ana@betstrike.pt', 
    @DataRegisto = '2025-01-01', @SaldoInicial = 50.00, @NovoId = @UserId3 OUTPUT;

PRINT 'Utilizadores criados: ' + CAST(@UserId1 AS VARCHAR) + ', ' + 
      CAST(@UserId2 AS VARCHAR) + ', ' + CAST(@UserId3 AS VARCHAR);

-- ============================================================
-- 2. Inserir jogos de teste (jornada 1)
-- ============================================================
DECLARE @JogoId INT;

EXEC sp_InserirJogo @CodigoJogo = 'FUT-2025-0101', @DataHora = '2025-04-20 15:00',
    @EquipaCasa = 'SL Benfica', @EquipaFora = 'FC Porto', 
    @Competicao = 'Primeira Liga', @Estado = 1, @NovoId = @JogoId OUTPUT;
PRINT 'Jogo 1 criado: ' + CAST(@JogoId AS VARCHAR);

EXEC sp_InserirJogo @CodigoJogo = 'FUT-2025-0102', @DataHora = '2025-04-20 17:30',
    @EquipaCasa = 'Sporting CP', @EquipaFora = 'SC Braga', 
    @Competicao = 'Primeira Liga', @Estado = 1, @NovoId = @JogoId OUTPUT;
PRINT 'Jogo 2 criado: ' + CAST(@JogoId AS VARCHAR);

EXEC sp_InserirJogo @CodigoJogo = 'FUT-2025-0103', @DataHora = '2025-04-20 20:00',
    @EquipaCasa = 'Vitória SC', @EquipaFora = 'Gil Vicente', 
    @Competicao = 'Primeira Liga', @Estado = 1, @NovoId = @JogoId OUTPUT;
PRINT 'Jogo 3 criado: ' + CAST(@JogoId AS VARCHAR);

-- Depositar dinheiro extra para testes
USE Pagamentos;
EXEC sp_DepositarDinheiro @UtilizadorId = 1, @Valor = 100.00;
EXEC sp_DepositarDinheiro @UtilizadorId = 2, @Valor = 100.00;
USE Apostas;

-- ============================================================
-- 3. Registar apostas de teste
-- ============================================================
DECLARE @ApostaId INT;

-- Tiago aposta 10€ no Benfica (tipo "1", odd 1.85)
EXEC sp_InserirAposta @JogoId = 1, @UtilizadorId = 1, @TipoAposta = '1',
    @ValorApostado = 10.00, @OddMomento = 1.85, @DataHora = GETDATE(), @NovoId = @ApostaId OUTPUT;
PRINT 'Aposta 1 criada: ' + CAST(@ApostaId AS VARCHAR);

-- João aposta 15€ no empate Benfica-Porto (tipo "X", odd 3.40)
EXEC sp_InserirAposta @JogoId = 1, @UtilizadorId = 2, @TipoAposta = 'X',
    @ValorApostado = 15.00, @OddMomento = 3.40, @DataHora = GETDATE(), @NovoId = @ApostaId OUTPUT;
PRINT 'Aposta 2 criada: ' + CAST(@ApostaId AS VARCHAR);

-- Tiago aposta 5€ no Sporting (tipo "1", odd 1.50)
EXEC sp_InserirAposta @JogoId = 2, @UtilizadorId = 1, @TipoAposta = '1',
    @ValorApostado = 5.00, @OddMomento = 1.50, @DataHora = GETDATE(), @NovoId = @ApostaId OUTPUT;
PRINT 'Aposta 3 criada: ' + CAST(@ApostaId AS VARCHAR);

-- ============================================================
-- 4. Verificar saldos após apostas
-- ============================================================
PRINT '--- Saldos após apostas ---';
SELECT u.Nome, s.SaldoAtual
FROM Utilizador u
INNER JOIN [Pagamentos].[dbo].[Saldo_Utilizador] s ON u.Id = s.UtilizadorId;

-- ============================================================
-- 5. Simular finalização do jogo 1 (Benfica 2-1 Porto)
-- ============================================================
PRINT '--- Simular jogo Benfica 2-1 Porto ---';

-- Passar para Em Curso
EXEC sp_AtualizarEstadoResultadoJogo @CodigoJogo = 'FUT-2025-0101', @NovoEstado = 2, 
    @GolosCasa = 0, @GolosFora = 0;

-- Passar para Finalizado com resultado
EXEC sp_AtualizarEstadoResultadoJogo @CodigoJogo = 'FUT-2025-0101', @NovoEstado = 3, 
    @GolosCasa = 2, @GolosFora = 1;

-- Resolver apostas
EXEC sp_ResolverApostasJogo @CodigoJogo = 'FUT-2025-0101';

-- ============================================================
-- 6. Verificar resolução
-- ============================================================
PRINT '--- Apostas após resolução ---';
SELECT a.Id, a.TipoAposta, a.ValorApostado, a.OddMomento, a.EstadoAposta,
       CASE a.EstadoAposta WHEN 1 THEN 'Pendente' WHEN 2 THEN 'Ganha' 
            WHEN 3 THEN 'Perdida' WHEN 4 THEN 'Anulada' END AS Descricao
FROM Aposta a WHERE a.JogoId = 1;

PRINT '--- Saldos finais ---';
SELECT u.Nome, s.SaldoAtual
FROM Utilizador u
INNER JOIN [Pagamentos].[dbo].[Saldo_Utilizador] s ON u.Id = s.UtilizadorId;

PRINT '--- Transações registadas ---';
SELECT * FROM [Pagamentos].[dbo].[Transacao] ORDER BY DataHora;

PRINT '=== Dados de teste inseridos e fluxo validado ===';
GO
