using Dapper;
using GestorApostas.Application.IRepository;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Exceptions;
using GestorApostas.Infrastructure.Data;
using System.Data;

namespace GestorApostas.Infrastructure.Repositories
{
    public class UtilizadorRepository : IUtilizadorRepository
    {
        private readonly IDbConnectionFactory _db;
        public UtilizadorRepository(IDbConnectionFactory db) { _db = db; }

        public async Task<int> CriarAsync(Utilizador utilizador)
        {
            using var conn = _db.CriarConexaoApostas();
            var p = new DynamicParameters();
            p.Add("@Nome", utilizador.Nome);
            p.Add("@Email", utilizador.Email);
            p.Add("@DataRegisto", utilizador.DataRegisto);
            p.Add("@SaldoInicial", 50.00m);
            p.Add("@NovoId", dbType: DbType.Int32, direction: ParameterDirection.Output);
            await conn.ExecuteAsync("sp_CriarUtilizador", p, commandType: CommandType.StoredProcedure);
            return p.Get<int>("@NovoId");
        }

        public async Task<Utilizador?> ObterPorIdAsync(int id)
        {
            using var conn = _db.CriarConexaoApostas();
            var p = new DynamicParameters();
            p.Add("@UtilizadorId", id);
            var r = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sp_ObterUtilizadorPorId", p, commandType: CommandType.StoredProcedure);
            if (r == null) return null;
            return new Utilizador
            {
                Id = (int)r.Id,
                Nome = (string)r.Nome,
                Email = (string)r.Email,
                DataRegisto = (DateTime)r.DataRegisto
            };
        }

        public async Task<decimal> ObterSaldoAsync(int utilizadorId)
        {
            using var conn = _db.CriarConexaoPagamentos();
            var p = new DynamicParameters();
            p.Add("@UtilizadorId", utilizadorId);
            var saldo = await conn.QueryFirstOrDefaultAsync<decimal?>(
                "sp_ObterSaldoUtilizador", p, commandType: CommandType.StoredProcedure);
            if (!saldo.HasValue)
                throw new NotFoundException($"Saldo do utilizador #{utilizadorId} não encontrado.");
            return saldo.Value;
        }

        public async Task DepositarAsync(int utilizadorId, decimal valor)
        {
            using var conn = _db.CriarConexaoPagamentos();
            var p = new DynamicParameters();
            p.Add("@UtilizadorId", utilizadorId);
            p.Add("@Valor", valor);
            await conn.ExecuteAsync("sp_DepositarDinheiro", p, commandType: CommandType.StoredProcedure);
        }
    }
}