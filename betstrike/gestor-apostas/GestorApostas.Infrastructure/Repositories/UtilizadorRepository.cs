using Dapper;
using GestorApostas.Application.Services.UtilizadorService;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Exceptions;
using GestorApostas.Infrastructure.Data;
using System.Data;

namespace GestorApostas.Infrastructure.Repositories
{
    public class UtilizadorRepository : IUtilizadorRepository
    {
        private readonly IDbConnectionFactory _dbFactory;

        public UtilizadorRepository(IDbConnectionFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        /// <summary>
        /// Cria utilizador de forma atómica nas duas BDs.
        /// 
        /// Estratégia: a SP sp_CriarUtilizador na BD Apostas faz o INSERT do utilizador
        /// e invoca (via Linked Server ou SP interna) a criação do saldo na BD Pagamentos.
        /// 
        /// Alternativa: se as duas BDs estiverem no mesmo servidor SQL, a SP pode
        /// fazer INSERT direto em [Pagamentos].[dbo].[Saldo_Utilizador].
        /// </summary>
        public async Task<int> CriarAsync(Utilizador utilizador)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@Nome", utilizador.Nome);
            parametros.Add("@Email", utilizador.Email);
            parametros.Add("@DataRegisto", utilizador.DataRegisto);
            parametros.Add("@SaldoInicial", 50.00m); // Promoção de plataforma: 50€
            parametros.Add("@NovoId", dbType: DbType.Int32, direction: ParameterDirection.Output);

            await conn.ExecuteAsync("sp_CriarUtilizador", parametros,
                commandType: CommandType.StoredProcedure);

            return parametros.Get<int>("@NovoId");
        }

        public async Task<Utilizador?> ObterPorIdAsync(int id)
        {
            using var conn = _dbFactory.CriarConexaoApostas();

            var parametros = new DynamicParameters();
            parametros.Add("@UtilizadorId", id);

            var r = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sp_ObterUtilizadorPorId", parametros,
                commandType: CommandType.StoredProcedure);

            if (r == null) return null;

            return new Utilizador
            {
                Id = (int)r.Id,
                Nome = (string)r.Nome,
                Email = (string)r.Email,
                DataRegisto = (DateTime)r.DataRegisto
            };
        }

        /// <summary>
        /// Consulta o saldo na BD Pagamentos.
        /// Pode ser feito via Linked Server ou conexão direta à BD Pagamentos.
        /// </summary>
        public async Task<decimal> ObterSaldoAsync(int utilizadorId)
        {
            // Opção A: consultar via SP na BD Apostas que faz cross-database query
            // Opção B: consultar diretamente na BD Pagamentos
            // Usamos Opção B para clareza

            using var conn = _dbFactory.CriarConexaoPagamentos();

            var parametros = new DynamicParameters();
            parametros.Add("@UtilizadorId", utilizadorId);

            var saldo = await conn.QueryFirstOrDefaultAsync<decimal?>(
                "sp_ObterSaldoUtilizador", parametros,
                commandType: CommandType.StoredProcedure);

            if (!saldo.HasValue)
                throw new NotFoundException($"Saldo do utilizador #{utilizadorId} não encontrado no sistema de pagamentos.");

            return saldo.Value;
        }
    }
}
