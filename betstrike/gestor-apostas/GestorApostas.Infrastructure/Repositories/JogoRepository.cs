using Dapper;
using GestorApostas.Application.IRepository;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Exceptions;
using GestorApostas.Infrastructure.Data;
using System.Data;

namespace GestorApostas.Infrastructure.Repositories
{
    public class JogoRepository : IJogoRepository
    {
        private readonly IDbConnectionFactory _dbFactory;

        public JogoRepository(IDbConnectionFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task<int> InserirAsync(Jogo jogo)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@CodigoJogo", jogo.CodigoJogo);
            parametros.Add("@DataHora", jogo.DataHora);
            parametros.Add("@EquipaCasa", jogo.EquipaCasa);
            parametros.Add("@EquipaFora", jogo.EquipaFora);
            parametros.Add("@Competicao", jogo.Competicao);
            parametros.Add("@Estado", (int)jogo.Estado);
            // Parâmetro de output para receber o ID gerado
            parametros.Add("@NovoId", dbType: DbType.Int32, direction: ParameterDirection.Output);

            await conn.ExecuteAsync("sp_InserirJogo", parametros, commandType: CommandType.StoredProcedure);

            return parametros.Get<int>("@NovoId");
        }

        public async Task AtualizarEstadoResultadoAsync(
            string codigoJogo, EstadoJogo novoEstado, int? golosCasa, int? golosFora)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@CodigoJogo", codigoJogo);
            parametros.Add("@NovoEstado", (int)novoEstado);
            parametros.Add("@GolosCasa", golosCasa);
            parametros.Add("@GolosFora", golosFora);

            await conn.ExecuteAsync("sp_AtualizarEstadoResultadoJogo", parametros,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<Jogo?> ObterPorIdAsync(int id)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@JogoId", id);

            var resultado = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sp_ObterJogoPorId", parametros, commandType: CommandType.StoredProcedure);

            if (resultado == null) return null;

            return new Jogo
            {
                Id = (int)resultado.Id,
                CodigoJogo = resultado.CodigoJogo,
                DataHora = resultado.DataHora,
                EquipaCasa = resultado.EquipaCasa,
                EquipaFora = resultado.EquipaFora,
                Competicao = resultado.Competicao,
                Estado = (EstadoJogo)(int)resultado.Estado
            };
        }

        public async Task<Jogo?> ObterPorCodigoAsync(string codigoJogo)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@CodigoJogo", codigoJogo);

            // A SP devolve os dados do jogo + nº apostas pendentes + volume total
            var resultado = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sp_ObterJogoPorCodigo", parametros, commandType: CommandType.StoredProcedure);

            if (resultado == null) return null;

            return new Jogo
            {
                Id = (int)resultado.Id,
                CodigoJogo = resultado.CodigoJogo,
                DataHora = resultado.DataHora,
                EquipaCasa = resultado.EquipaCasa,
                EquipaFora = resultado.EquipaFora,
                Competicao = resultado.Competicao,
                Estado = (EstadoJogo)(int)resultado.Estado,
                NumeroApostasPendentes = resultado.NumeroApostasPendentes,
                VolumeTotalApostado = resultado.VolumeTotalApostado
            };
        }

        public async Task<IEnumerable<Jogo>> ListarAsync(DateTime? data, EstadoJogo? estado, string? competicao)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@Data", data);
            parametros.Add("@Estado", estado.HasValue ? (int?)estado.Value : null);
            parametros.Add("@Competicao", competicao);

            var resultados = await conn.QueryAsync<dynamic>(
                "sp_ConsultarJogos", parametros, commandType: CommandType.StoredProcedure);

            return resultados.Select(r => new Jogo
            {
                Id = (int)r.Id,
                CodigoJogo = r.CodigoJogo,
                DataHora = r.DataHora,
                EquipaCasa = r.EquipaCasa,
                EquipaFora = r.EquipaFora,
                Competicao = r.Competicao,
                Estado = (EstadoJogo)(int)r.Estado
            });
        }

        public async Task RemoverAsync(string codigoJogo)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@CodigoJogo", codigoJogo);

            await conn.ExecuteAsync("sp_RemoverJogo", parametros,
                commandType: CommandType.StoredProcedure);
        }
    }
}
