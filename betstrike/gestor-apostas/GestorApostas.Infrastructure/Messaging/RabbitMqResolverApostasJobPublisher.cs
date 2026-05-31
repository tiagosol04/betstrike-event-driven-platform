using GestorApostas.Application.Messaging;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GestorApostas.Infrastructure.Messaging;

public sealed class RabbitMqResolverApostasJobPublisher : IResolverApostasJobPublisher
{
    private const string QueueName = "resolver-apostas-queue";

    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqResolverApostasJobPublisher> _logger;

    public RabbitMqResolverApostasJobPublisher(
        IConfiguration configuration,
        ILogger<RabbitMqResolverApostasJobPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task PublishAsync(
        string codigoJogo,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigoJogo))
        {
            throw new ArgumentException(
                "O código do jogo é obrigatório.",
                nameof(codigoJogo));
        }

        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:HostName"] ?? "localhost",
            Port = int.TryParse(_configuration["RabbitMQ:Port"], out var port) ? port : 5672,
            UserName = _configuration["RabbitMQ:UserName"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest",
            VirtualHost = _configuration["RabbitMQ:VirtualHost"] ?? "/"
        };

        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var message = new
        {
            MessageId = Guid.NewGuid(),
            CodigoJogo = codigoJogo,
            CriadoEm = DateTime.UtcNow
        };

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json"
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueName,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "Job de resolução de apostas publicado no RabbitMQ. Queue={Queue}, CodigoJogo={CodigoJogo}",
            QueueName,
            codigoJogo);
    }
}