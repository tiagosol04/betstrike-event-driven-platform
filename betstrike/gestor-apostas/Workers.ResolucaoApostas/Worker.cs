using GestorApostas.Application.Messaging;
using GestorApostas.Application.Services.MultiplaService;
using GestorApostas.Application.Services.ResolverApostasJogo;
using GestorApostas.Infrastructure.Messaging;
using Prometheus;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using Workers.ResolucaoApostas.Messages;
using Workers.ResolucaoApostas.Metrics;

namespace BetStrike.Workers.ResolucaoApostas;

public sealed class Worker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<Worker> _logger;

    private IConnection? _connection;
    private IChannel? _channel;

    private int RetryTtlMs => _configuration.GetValue<int>(
        "RabbitMQ:ResolverApostas:RetryTtlMs",
        10_000);

    private int MaxRetries => _configuration.GetValue<int>(
        "RabbitMQ:ResolverApostas:MaxRetries",
        3);

    public Worker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<Worker> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:HostName"] ?? "localhost",
            Port = int.TryParse(_configuration["RabbitMQ:Port"], out var port) ? port : 5672,
            UserName = _configuration["RabbitMQ:UserName"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest",
            VirtualHost = _configuration["RabbitMQ:VirtualHost"] ?? "/"
        };

        _connection = await factory.CreateConnectionAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await ResolverApostasRabbitMqTopology.EnsureAsync(
            _channel,
            RetryTtlMs,
            stoppingToken);

        await _channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            await ProcessMessageAsync(ea, stoppingToken);
        };

        await _channel.BasicConsumeAsync(
            queue: ResolverApostasRabbitMqTopology.MainQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "Worker de resolução de apostas ativo. Queue={Queue}, RetryQueue={RetryQueue}, DLQ={DLQ}",
            ResolverApostasRabbitMqTopology.MainQueue,
            ResolverApostasRabbitMqTopology.RetryQueue,
            ResolverApostasRabbitMqTopology.DeadLetterQueue);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Worker de resolução de apostas a terminar.");
        }
    }

    private async Task ProcessMessageAsync(
    BasicDeliverEventArgs ea,
    CancellationToken cancellationToken)
    {
        if (_channel is null)
        {
            return;
        }

        try
        {
            WorkerMetrics.JobsRecebidosTotal.Inc();

            using var duration = WorkerMetrics.JobDurationSeconds.NewTimer();

            var json = Encoding.UTF8.GetString(ea.Body.ToArray());

            var message = JsonSerializer.Deserialize<ResolverApostasJogoMessage>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (message is null || string.IsNullOrWhiteSpace(message.CodigoJogo))
            {
                _logger.LogWarning(
                    "Mensagem inválida recebida no worker. A enviar para DLQ. Json={Json}",
                    json);

                WorkerMetrics.JobsFalhadosTotal
                    .WithLabels("mensagem_invalida")
                    .Inc();

                await PublishToDeadLetterAsync(
                    ea,
                    GetRetryCount(ea.BasicProperties.Headers),
                    "Mensagem inválida ou sem CodigoJogo.",
                    CancellationToken.None);

                WorkerMetrics.JobsDlqTotal
                    .WithLabels("mensagem_invalida")
                    .Inc();

                await _channel.BasicAckAsync(
                    deliveryTag: ea.DeliveryTag,
                    multiple: false,
                    cancellationToken: CancellationToken.None);

                return;
            }

            if (message.CodigoJogo == "FORCAR-ERRO")
            {
                throw new InvalidOperationException("Falha controlada para teste de retry/DLQ.");
            }

            var amqpPriority = ea.BasicProperties.Priority;
            var nomePrioridade = PrioridadeJob.NomePrioridade(amqpPriority);

            _logger.LogInformation(
                "A resolver apostas do jogo {CodigoJogo}. MessageId={MessageId}, Prioridade={Prioridade}, NivelPrioridade={NivelPrioridade}",
                message.CodigoJogo,
                message.MessageId,
                amqpPriority,
                nomePrioridade);

            using var scope = _scopeFactory.CreateScope();

            var useCase = scope.ServiceProvider
                .GetRequiredService<IResolverApostasJogo>();

            await useCase.ExecuteAsync(
                message.CodigoJogo,
                cancellationToken);

            var multiplaService = scope.ServiceProvider
                .GetRequiredService<IMultiplaService>();

            await multiplaService.ResolverMultiplasParaJogoAsync(
                message.CodigoJogo,
                message.Estado,
                message.GolosCasa,
                message.GolosFora);

            await _channel.BasicAckAsync(
                deliveryTag: ea.DeliveryTag,
                multiple: false,
                cancellationToken: cancellationToken);

            WorkerMetrics.JobsProcessadosTotal.Inc();
            WorkerMetrics.JobsPorPrioridadeTotal
                .WithLabels(nomePrioridade)
                .Inc();

            _logger.LogInformation(
                "Apostas resolvidas com sucesso para o jogo {CodigoJogo}. Prioridade={Prioridade}, NivelPrioridade={NivelPrioridade}",
                message.CodigoJogo,
                amqpPriority,
                nomePrioridade);
        }
        catch (Exception ex)
        {
            var retryCount = GetRetryCount(ea.BasicProperties.Headers);

            WorkerMetrics.JobsFalhadosTotal
                .WithLabels("erro_processamento")
                .Inc();

            _logger.LogError(
                ex,
                "Erro ao resolver apostas. RetryCount={RetryCount}, DeliveryTag={DeliveryTag}",
                retryCount,
                ea.DeliveryTag);

            if (retryCount >= MaxRetries)
            {
                await PublishToDeadLetterAsync(
                    ea,
                    retryCount,
                    ex.Message,
                    CancellationToken.None);

                WorkerMetrics.JobsDlqTotal
                    .WithLabels("max_retries")
                    .Inc();

                await _channel.BasicAckAsync(
                    deliveryTag: ea.DeliveryTag,
                    multiple: false,
                    cancellationToken: CancellationToken.None);

                _logger.LogError(
                    "Mensagem enviada para DLQ após {RetryCount} tentativas.",
                    retryCount);

                return;
            }

            await PublishToRetryAsync(
                ea,
                retryCount + 1,
                ex.Message,
                CancellationToken.None);

            WorkerMetrics.JobsRetryTotal
                .WithLabels((retryCount + 1).ToString())
                .Inc();

            await _channel.BasicAckAsync(
                deliveryTag: ea.DeliveryTag,
                multiple: false,
                cancellationToken: CancellationToken.None);

            _logger.LogWarning(
                "Mensagem enviada para retry. Próxima tentativa={RetryCount}",
                retryCount + 1);
        }
    }

    private static int GetRetryCount(
        IDictionary<string, object?>? headers)
    {
        if (headers is null)
        {
            return 0;
        }

        if (!headers.TryGetValue("x-retry-count", out var value) || value is null)
        {
            return 0;
        }

        return value switch
        {
            int i => i,
            long l => (int)l,
            byte[] bytes when int.TryParse(Encoding.UTF8.GetString(bytes), out var parsed) => parsed,
            string s when int.TryParse(s, out var parsed) => parsed,
            _ => 0
        };
    }

    private static Dictionary<string, object?> CopyHeaders(
        IDictionary<string, object?>? source)
    {
        var headers = new Dictionary<string, object?>();

        if (source is null)
        {
            return headers;
        }

        foreach (var item in source)
        {
            headers[item.Key] = item.Value;
        }

        return headers;
    }

    private async Task PublishToRetryAsync(
        BasicDeliverEventArgs ea,
        int retryCount,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        if (_channel is null)
        {
            return;
        }

        var headers = CopyHeaders(ea.BasicProperties.Headers);

        headers["x-retry-count"] = retryCount;
        headers["x-last-error"] = errorMessage;
        headers["x-failed-at-utc"] = DateTime.UtcNow.ToString("O");

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = ea.BasicProperties.ContentType ?? "application/json",
            Priority = ea.BasicProperties.Priority,
            Headers = headers
        };

        await _channel.BasicPublishAsync(
            exchange: ResolverApostasRabbitMqTopology.RetryExchange,
            routingKey: ResolverApostasRabbitMqTopology.RetryRoutingKey,
            mandatory: false,
            basicProperties: properties,
            body: ea.Body,
            cancellationToken: cancellationToken);
    }

    private async Task PublishToDeadLetterAsync(
        BasicDeliverEventArgs ea,
        int retryCount,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        if (_channel is null)
        {
            return;
        }

        var headers = CopyHeaders(ea.BasicProperties.Headers);

        headers["x-retry-count"] = retryCount;
        headers["x-dead-letter-error"] = errorMessage;
        headers["x-dead-lettered-at-utc"] = DateTime.UtcNow.ToString("O");

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = ea.BasicProperties.ContentType ?? "application/json",
            Headers = headers
        };

        await _channel.BasicPublishAsync(
            exchange: ResolverApostasRabbitMqTopology.DeadLetterExchange,
            routingKey: ResolverApostasRabbitMqTopology.DeadLetterRoutingKey,
            mandatory: false,
            basicProperties: properties,
            body: ea.Body,
            cancellationToken: cancellationToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null)
        {
            await _channel.CloseAsync(cancellationToken);
        }

        if (_connection is not null)
        {
            await _connection.CloseAsync(cancellationToken);
        }

        await base.StopAsync(cancellationToken);
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();

        base.Dispose();
    }
}