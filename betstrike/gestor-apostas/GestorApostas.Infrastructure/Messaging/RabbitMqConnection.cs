using RabbitMQ.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GestorApostas.Infrastructure.Messaging
{
    /// <summary>
    /// Gere a conexão ao RabbitMQ broker.
    /// Lê config do appsettings.json secção "RabbitMQ".
    /// Reutiliza a mesma conexão (é thread-safe).
    /// </summary>
    public interface IRabbitMqConnection : IDisposable
    {
        /// <summary>Cria um novo channel para consumir/publicar mensagens.</summary>
        Task<IChannel> CreateChannelAsync();
        bool IsConnected { get; }
    }

    public class RabbitMqConnection : IRabbitMqConnection
    {
        private readonly ConnectionFactory _factory;
        private readonly ILogger<RabbitMqConnection> _logger;
        private IConnection? _connection;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public bool IsConnected => _connection is { IsOpen: true };

        public RabbitMqConnection(IConfiguration configuration, ILogger<RabbitMqConnection> logger)
        {
            _logger = logger;

            var section = configuration.GetSection("RabbitMQ");

            _factory = new ConnectionFactory
            {
                HostName = section["HostName"] ?? "localhost",
                Port = int.Parse(section["Port"] ?? "5672"),
                UserName = section["UserName"] ?? "guest",
                Password = section["Password"] ?? "guest",
                VirtualHost = section["VirtualHost"] ?? "/",
                // Reconnect automático
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };

            _logger.LogInformation(
                "RabbitMQ configurado: {Host}:{Port}, VHost={VHost}",
                _factory.HostName, _factory.Port, _factory.VirtualHost);
        }

        public async Task<IChannel> CreateChannelAsync()
        {
            await EnsureConnectedAsync();
            return await _connection!.CreateChannelAsync();
        }

        private async Task EnsureConnectedAsync()
        {
            if (IsConnected) return;

            await _lock.WaitAsync();
            try
            {
                if (IsConnected) return;

                _logger.LogInformation("A conectar ao RabbitMQ...");
                _connection = await _factory.CreateConnectionAsync();
                _logger.LogInformation("Conectado ao RabbitMQ com sucesso.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao conectar ao RabbitMQ. O consumer vai tentar reconectar.");
                throw;
            }
            finally
            {
                _lock.Release();
            }
        }

        public void Dispose()
        {
            _connection?.Dispose();
        }
    }
}
