using Dapper;
using GestorApostas.Application.IRepository;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Infrastructure.Data;
using System.Data;

namespace GestorApostas.Infrastructure.Repositories
{
    public class ApostaRepository : IApostaRepository
    {
        private readonly IDbConnectionFactory _dbFactory;

        public ApostaRepository(IDbConnectionFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        /// <summary>
        /// Insere aposta via sp_InserirAposta.
        /// A SP faz: INSERT na Aposta + cria transação AP + debita saldo.
        /// </summary>
        public async Task<int> InserirAsync(Aposta aposta)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@JogoId", aposta.JogoId);
            parametros.Add("@UtilizadorId", aposta.UtilizadorId);
            parametros.Add("@TipoAposta", aposta.TipoAposta);
            parametros.Add("@ValorApostado", aposta.ValorApostado);
            parametros.Add("@OddMomento", aposta.OddMomento);
            parametros.Add("@DataHora", aposta.DataHora);
            parametros.Add("@NovoId", dbType: DbType.Int32, direction: ParameterDirection.Output);

            await conn.ExecuteAsync("sp_InserirAposta", parametros,
                commandType: CommandType.StoredProcedure);

            return parametros.Get<int>("@NovoId");
        }

        /// <summary>
        /// Cancela aposta via sp_CancelarAposta.
        /// A SP valida se o jogo está Agendado, muda estado para Anulada,
        /// e o Trigger trata do reembolso.
        /// </summary>
        public async Task CancelarAsync(int apostaId)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@ApostaId", apostaId);

            await conn.ExecuteAsync("sp_CancelarAposta", parametros,
                commandType: CommandType.StoredProcedure);
        }

        /// <summary>
        /// Resolve todas as apostas pendentes de um jogo via sp_ResolverApostasJogo.
        /// Se Finalizado: compara resultado com tipo de aposta → Ganha/Perdida.
        /// Se Cancelado/Adiado: marca todas como Anuladas → Trigger faz reembolso.
        /// </summary>
        public async Task ResolverApostasJogoAsync(string codigoJogo)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@CodigoJogo", codigoJogo);

            await conn.ExecuteAsync("sp_ResolverApostasJogo", parametros,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<Aposta?> ObterPorIdAsync(int id)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@ApostaId", id);

            var resultado = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sp_ObterApostaPorId", parametros, commandType: CommandType.StoredProcedure);

            if (resultado == null) return null;

            return MapearAposta(resultado);
        }

        public async Task<IEnumerable<Aposta>> ListarAsync(
            int? utilizadorId, string? codigoJogo, EstadoAposta? estado,
            DateTime? dataInicio, DateTime? dataFim)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@UtilizadorId", utilizadorId);
            parametros.Add("@CodigoJogo", codigoJogo);
            parametros.Add("@Estado", estado.HasValue ? (int?)estado.Value : null);
            parametros.Add("@DataInicio", dataInicio);
            parametros.Add("@DataFim", dataFim);

            var resultados = await conn.QueryAsync<dynamic>(
                "sp_ConsultarApostas", parametros, commandType: CommandType.StoredProcedure);

            return resultados.Select(MapearAposta);
        }

        // ===== Helper de mapeamento =====

        private static Aposta MapearAposta(dynamic r)
        {
            return new Aposta
            {
                Id = (int)r.Id,
                JogoId = (int)r.JogoId,
                CodigoJogo = r.CodigoJogo,
                UtilizadorId = (int)r.UtilizadorId,
                TipoAposta = (string)r.TipoAposta,
                ValorApostado = (decimal)r.ValorApostado,
                OddMomento = (decimal)r.OddMomento,
                EstadoAposta = (EstadoAposta)(int)r.EstadoAposta,
                DataHora = (DateTime)r.DataHora
            };
        }
    }
}
