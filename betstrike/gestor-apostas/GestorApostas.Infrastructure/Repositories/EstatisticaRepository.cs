using Dapper;
using GestorApostas.Application.Services.EstatisticaService;
using GestorApostas.Infrastructure.Data;
using System.Data;

namespace GestorApostas.Infrastructure.Repositories
{
    public class EstatisticaRepository : IEstatisticaRepository
    {
        private readonly IDbConnectionFactory _dbFactory;

        public EstatisticaRepository(IDbConnectionFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task<EstatisticasJogo?> ObterPorJogoAsync(string codigoJogo)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@CodigoJogo", codigoJogo);

            var r = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sp_ConsultarEstatisticasJogo", parametros,
                commandType: CommandType.StoredProcedure);

            if (r == null) return null;

            return new EstatisticasJogo
            {
                CodigoJogo = (string)r.CodigoJogo,
                TotalApostado = (decimal)r.TotalApostado,
                NumeroApostas = (int)r.NumeroApostas,
                ApostasTipo1 = (int)r.ApostasTipo1,
                ApostasTipoX = (int)r.ApostasTipoX,
                ApostasTipo2 = (int)r.ApostasTipo2,
                ApostasPendentes = (int)r.ApostasPendentes,
                ApostasGanhas = (int)r.ApostasGanhas,
                ApostasPerdidas = (int)r.ApostasPerdidas,
                ApostasAnuladas = (int)r.ApostasAnuladas,
                MargemPlataforma = (decimal)r.MargemPlataforma
            };
        }

        public async Task<EstatisticasCompeticao?> ObterPorCompeticaoAsync(string competicao)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@Competicao", competicao);

            var r = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sp_ConsultarEstatisticasCompeticao", parametros,
                commandType: CommandType.StoredProcedure);

            if (r == null) return null;

            return new EstatisticasCompeticao
            {
                Competicao = (string)r.Competicao,
                TotalJogos = (int)r.TotalJogos,
                MediaGolosPorJogo = (decimal)r.MediaGolosPorJogo,
                VolumeTotalApostado = (decimal)r.VolumeTotalApostado,
                TaxaVitoriaCasa = (decimal)r.TaxaVitoriaCasa,
                TaxaEmpate = (decimal)r.TaxaEmpate,
                TaxaVitoriaFora = (decimal)r.TaxaVitoriaFora
            };
        }
    }
}
