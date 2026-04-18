using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace GestorApostas.Infrastructure.Messaging
{
    public interface IRabbitMqConnection : IDisposable
    {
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

            var hostName = section["HostName"];
            var userName = section["UserName"];
            var password = section["Password"];
            var virtualHost = section["VirtualHost"] ?? "/";
            var portValue = section["Port"];

            if (string.IsNullOrWhiteSpace(hostName))
            {
                throw new InvalidOperationException("RabbitMQ:HostName não está configurado.");
            }

            if (!int.TryParse(portValue, out var port))
            {
                throw new InvalidOperationException("RabbitMQ:Port é inválido.");
            }

            _factory = new ConnectionFactory
            {
                HostName = hostName,
                Port = port,
                UserName = userName ?? "guest",
                Password = password ?? "guest",
                VirtualHost = virtualHost,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };

            _logger.LogInformation(
                "RabbitMQ configurado em {Host}:{Port} (VHost: {VHost})",
                _factory.HostName,
                _factory.Port,
                _factory.VirtualHost);
        }

        public async Task<IChannel> CreateChannelAsync()
        {
            await EnsureConnectedAsync();
            return await _connection!.CreateChannelAsync();
        }

        private async Task EnsureConnectedAsync()
        {
            if (IsConnected)
            {
                return;
            }

            await _lock.WaitAsync();

            try
            {
                if (IsConnected)
                {
                    return;
                }

                _logger.LogInformation("A conectar ao RabbitMQ...");
                _connection = await _factory.CreateConnectionAsync();
                _logger.LogInformation("Conectado ao RabbitMQ com sucesso.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao conectar ao RabbitMQ.");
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
            _lock.Dispose();
        }
    }
}