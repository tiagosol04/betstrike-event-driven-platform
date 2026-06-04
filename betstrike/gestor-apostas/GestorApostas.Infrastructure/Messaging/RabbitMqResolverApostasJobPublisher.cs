using GestorApostas.Application.Messaging;
using GestorApostas.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace GestorApostas.Infrastructure.Messaging;

public sealed class RabbitMqResolverApostasJobPublisher : IResolverApostasJobPublisher
{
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
        EstadoJogo estado,
        int? golosCasa,
        int? golosFora,
        CancellationToken cancellationToken = default,
        byte prioridade = PrioridadeJob.Normal)
    {
        if (string.IsNullOrWhiteSpace(codigoJogo))
        {
            throw new ArgumentException(
                "O código do jogo é obrigatório.",
                nameof(codigoJogo));
        }

        var retryTtlMs = _configuration.GetValue<int>(
            "RabbitMQ:ResolverApostas:RetryTtlMs",
            10_000);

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

        await ResolverApostasRabbitMqTopology.EnsureAsync(
            channel,
            retryTtlMs,
            cancellationToken);

        var nomePrioridade = PrioridadeJob.NomePrioridade(prioridade);

        var message = new
        {
            MessageId = Guid.NewGuid(),
            CodigoJogo = codigoJogo,
            Estado = estado,
            GolosCasa = golosCasa,
            GolosFora = golosFora,
            Prioridade = prioridade,
            NivelPrioridade = nomePrioridade,
            CriadoEm = DateTime.UtcNow
        };

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            Priority = prioridade,
            Headers = new Dictionary<string, object?>
            {
                ["x-retry-count"] = 0,
                ["x-original-source"] = "gestor-apostas-api",
                ["x-created-at-utc"] = DateTime.UtcNow.ToString("O"),
                ["x-priority-level"] = nomePrioridade
            }
        };

        await channel.BasicPublishAsync(
            exchange: ResolverApostasRabbitMqTopology.MainExchange,
            routingKey: ResolverApostasRabbitMqTopology.MainRoutingKey,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "Job de resolução publicado. Exchange={Exchange}, CodigoJogo={CodigoJogo}, Estado={Estado}, Prioridade={Prioridade}, NivelPrioridade={NivelPrioridade}, Resultado={GolosCasa}-{GolosFora}",
            ResolverApostasRabbitMqTopology.MainExchange,
            codigoJogo,
            estado,
            prioridade,
            nomePrioridade,
            golosCasa,
            golosFora);
    }
}
