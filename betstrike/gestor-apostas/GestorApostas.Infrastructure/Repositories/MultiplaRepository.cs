using Dapper;
using GestorApostas.Application.IRepository;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Exceptions;
using GestorApostas.Infrastructure.Data;
using System.Data;

namespace GestorApostas.Infrastructure.Repositories
{
    public class MultiplaRepository : IMultiplaRepository
    {
        private readonly IDbConnectionFactory _dbFactory;

        public MultiplaRepository(IDbConnectionFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        /// <summary>
        /// Criação atómica: valida saldo → insere cabeça → insere selecções →
        /// debita saldo → cria transação AP. Tudo numa transação SQL.
        /// Se qualquer passo falhar, rollback completo — saldo e dados intactos.
        /// </summary>
        public async Task<int> InserirMultiplaAsync(MultiplaAposta m)
        {
            using var conn = _dbFactory.CriarConexaoApostas();
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                // ── 1. Validar saldo (cross-db, dentro da mesma transação local) ──
                var saldo = await conn.QueryFirstOrDefaultAsync<decimal?>(
                    "SELECT SaldoAtual FROM [Pagamentos].[dbo].[Saldo_Utilizador] WHERE UtilizadorId = @uid",
                    new { uid = m.UtilizadorId }, tx);

                if (saldo is null)
                    throw new BusinessRuleException("Utilizador sem saldo no sistema de pagamentos.");
                if (saldo < m.ValorApostado)
                    throw new BusinessRuleException(
                        $"Saldo insuficiente. Saldo disponível: {saldo:F2}€, valor da múltipla: {m.ValorApostado:F2}€.");

                // ── 2. Inserir cabeça da múltipla ──────────────────────────────
                var id = await conn.QuerySingleAsync<int>(@"
                    INSERT INTO MultiplaAposta
                        (UtilizadorId, ValorApostado, OddCombinada, PremioPotencial, Estado, DataHora)
                    OUTPUT INSERTED.Id
                    VALUES (@UtilizadorId, @ValorApostado, @OddCombinada, @PremioPotencial, 1, @DataHora)",
                    new
                    {
                        m.UtilizadorId, m.ValorApostado, m.OddCombinada,
                        m.PremioPotencial, m.DataHora
                    }, tx);

                // ── 3. Inserir todas as selecções ──────────────────────────────
                foreach (var sel in m.Selecoes)
                {
                    await conn.ExecuteAsync(@"
                        INSERT INTO MultiplaSelecao
                            (MultiplaId, JogoId, CodigoJogo, TipoAposta, OddMomento, Resultado)
                        VALUES (@MultiplaId, @JogoId, @CodigoJogo, @TipoAposta, @OddMomento, NULL)",
                        new
                        {
                            MultiplaId = id,
                            sel.JogoId,
                            sel.CodigoJogo,
                            sel.TipoAposta,
                            sel.OddMomento
                        }, tx);
                }

                // ── 4. Debitar saldo (só após selecções todas inseridas) ────────
                await conn.ExecuteAsync(@"
                    UPDATE [Pagamentos].[dbo].[Saldo_Utilizador]
                    SET SaldoAtual = SaldoAtual - @Valor,
                        UltimaAtualizacao = GETDATE()
                    WHERE UtilizadorId = @UtilizadorId",
                    new { Valor = m.ValorApostado, m.UtilizadorId }, tx);

                // ── 5. Registar transação AP em Pagamentos ─────────────────────
                await conn.ExecuteAsync(@"
                    INSERT INTO [Pagamentos].[dbo].[Transacao]
                        (ApostaId, UtilizadorId, TipoTransacao, Valor, DataHora, EstadoTransacao)
                    VALUES (NULL, @UtilizadorId, 'AP', @Valor, GETDATE(), 2)",
                    new { m.UtilizadorId, Valor = m.ValorApostado }, tx);

                tx.Commit();
                return id;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public async Task AnularSelecoesPorJogoAsync(string codigoJogo)
        {
            using var conn = _dbFactory.CriarConexaoApostas();
            await conn.ExecuteAsync(
                "UPDATE MultiplaSelecao SET Resultado = 2 WHERE CodigoJogo = @CodigoJogo AND Resultado IS NULL",
                new { CodigoJogo = codigoJogo });
        }

        public async Task ResolverSelecoesPorResultadoAsync(string codigoJogo, int golosCasa, int golosFora)
        {
            using var conn = _dbFactory.CriarConexaoApostas();
            await conn.ExecuteAsync(@"
                UPDATE MultiplaSelecao
                SET Resultado = CASE
                    WHEN TipoAposta = '1' AND @GolosCasa >  @GolosFora THEN 1
                    WHEN TipoAposta = 'X' AND @GolosCasa =  @GolosFora THEN 1
                    WHEN TipoAposta = '2' AND @GolosFora >  @GolosCasa THEN 1
                    ELSE 0
                END
                WHERE CodigoJogo = @CodigoJogo AND Resultado IS NULL",
                new { CodigoJogo = codigoJogo, GolosCasa = golosCasa, GolosFora = golosFora });
        }

        public async Task ResolverMultiplaAsync(int multiplaId)
        {
            using var conn = _dbFactory.CriarConexaoApostas();
            var p = new DynamicParameters();
            p.Add("@MultiplaId", multiplaId);
            await conn.ExecuteAsync("sp_ResolverMultipla", p, commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<MultiplaAposta>> ListarPorUtilizadorAsync(int utilizadorId)
        {
            using var conn = _dbFactory.CriarConexaoApostas();
            var p = new DynamicParameters();
            p.Add("@UtilizadorId", utilizadorId);
            var rows = await conn.QueryAsync<dynamic>(
                "sp_ConsultarMultiplas", p, commandType: CommandType.StoredProcedure);

            var dict = new Dictionary<int, MultiplaAposta>();
            foreach (var r in rows)
            {
                int mid = (int)r.Id;
                if (!dict.TryGetValue(mid, out var ma))
                {
                    ma = new MultiplaAposta
                    {
                        Id              = mid,
                        UtilizadorId    = (int)r.UtilizadorId,
                        ValorApostado   = (decimal)r.ValorApostado,
                        OddCombinada    = (decimal)r.OddCombinada,
                        PremioPotencial = (decimal)r.PremioPotencial,
                        Estado          = (EstadoAposta)(int)r.Estado,
                        DataHora        = (DateTime)r.DataHora
                    };
                    dict[mid] = ma;
                }
                ma.Selecoes.Add(new MultiplaSelecao
                {
                    Id         = (int)r.SelecaoId,
                    MultiplaId = mid,
                    JogoId     = (int)r.JogoId,
                    CodigoJogo = (string)r.CodigoJogo,
                    TipoAposta = (string)r.TipoAposta,
                    OddMomento = (decimal)r.OddMomento,
                    Resultado  = r.Resultado is DBNull || r.Resultado == null
                        ? (int?)null : (int)r.Resultado
                });
            }
            return dict.Values;
        }

        public async Task<IEnumerable<int>> ObterMultiplaIdsPorCodigoJogoAsync(string codigoJogo)
        {
            using var conn = _dbFactory.CriarConexaoApostas();
            return await conn.QueryAsync<int>(
                @"SELECT DISTINCT MultiplaId FROM MultiplaSelecao
                  WHERE CodigoJogo = @CodigoJogo AND Resultado IS NULL",
                new { CodigoJogo = codigoJogo });
        }
    }
}
