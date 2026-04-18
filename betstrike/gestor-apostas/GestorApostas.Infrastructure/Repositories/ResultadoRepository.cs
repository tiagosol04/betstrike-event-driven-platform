using Dapper;
using GestorApostas.Application.Services.ResultadoService;
using GestorApostas.Domain.Entities;
using GestorApostas.Infrastructure.Data;
using System.Data;

namespace GestorApostas.Infrastructure.Repositories
{
    public class ResultadoRepository : IResultadoRepository
    {
        private readonly IDbConnectionFactory _dbFactory;

        public ResultadoRepository(IDbConnectionFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task<int> InserirAsync(Resultado resultado)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@JogoId", resultado.JogoId);
            parametros.Add("@GolosCasa", resultado.GolosCasa);
            parametros.Add("@GolosFora", resultado.GolosFora);
            parametros.Add("@UltimaAtualizacao", resultado.UltimaAtualizacao);
            parametros.Add("@NovoId", dbType: DbType.Int32, direction: ParameterDirection.Output);

            await conn.ExecuteAsync("sp_InserirResultado", parametros,
                commandType: CommandType.StoredProcedure);

            return parametros.Get<int>("@NovoId");
        }

        public async Task<Resultado?> ObterPorCodigoJogoAsync(string codigoJogo)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@CodigoJogo", codigoJogo);

            var r = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sp_ObterResultadoPorCodigoJogo", parametros,
                commandType: CommandType.StoredProcedure);

            if (r == null) return null;

            return new Resultado
            {
                Id = (int)r.Id,
                JogoId = (int)r.JogoId,
                GolosCasa = (int)r.GolosCasa,
                GolosFora = (int)r.GolosFora,
                UltimaAtualizacao = (DateTime)r.UltimaAtualizacao
            };
        }
    }
}
