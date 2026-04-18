using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;

namespace GestorApostas.Infrastructure.Data
{
    /// <summary>
    /// Fábrica de conexões à base de dados.
    /// Centraliza a criação de conexões SQL Server para ambas as BDs.
    /// Usa as connection strings definidas no appsettings.json.
    /// </summary>
    public interface IDbConnectionFactory
    {
        /// <summary>Cria conexão à BD "Apostas"</summary>
        IDbConnection CriarConexaoApostas();

        /// <summary>Cria conexão à BD "Pagamentos"</summary>
        IDbConnection CriarConexaoPagamentos();
    }

    public class DbConnectionFactory : IDbConnectionFactory
    {
        private readonly string _apostasConnectionString;
        private readonly string _pagamentosConnectionString;

        public DbConnectionFactory(IConfiguration configuration)
        {
            _apostasConnectionString = configuration.GetConnectionString("ApostasDB")
                ?? throw new InvalidOperationException("Connection string 'ApostasDB' não encontrada no appsettings.json");

            _pagamentosConnectionString = configuration.GetConnectionString("PagamentosDB")
                ?? throw new InvalidOperationException("Connection string 'PagamentosDB' não encontrada no appsettings.json");
        }

        public IDbConnection CriarConexaoApostas()
        {
            return new SqlConnection(_apostasConnectionString);
        }

        public IDbConnection CriarConexaoPagamentos()
        {
            return new SqlConnection(_pagamentosConnectionString);
        }
    }
}
