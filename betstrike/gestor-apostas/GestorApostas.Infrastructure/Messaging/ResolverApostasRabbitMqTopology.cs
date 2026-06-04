using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using System.Collections.Generic;

namespace GestorApostas.Infrastructure.Messaging
{
    public static class ResolverApostasRabbitMqTopology
    {
        public const string MainExchange = "resolver-apostas.exchange";
        public const string MainQueue = "resolver-apostas-queue";
        public const string MainRoutingKey = "resolver-apostas";

        public const string RetryExchange = "resolver-apostas.retry.exchange";
        public const string RetryQueue = "resolver-apostas-retry-queue";
        public const string RetryRoutingKey = "resolver-apostas.retry";

        public const string DeadLetterExchange = "resolver-apostas.dlx";
        public const string DeadLetterQueue = "resolver-apostas-dlq";
        public const string DeadLetterRoutingKey = "resolver-apostas.dlq";

        // Prioridade máxima suportada pela fila principal (0-10)
        public const int MaxPriority = 10;

        public static async Task EnsureAsync(
            IChannel channel,
            int retryTtlMs,
            CancellationToken cancellationToken = default)
        {
            await channel.ExchangeDeclareAsync(
                exchange: MainExchange,
                type: ExchangeType.Direct,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

            // Declarar a fila principal com suporte a prioridades (x-max-priority).
            // Se a fila já existir sem este argumento, o RabbitMQ responde com
            // PRECONDITION_FAILED (406) — é necessário apagá-la manualmente uma vez:
            //   RabbitMQ Management UI → Queues → resolver-apostas-queue → Delete
            //   ou: rabbitmqctl delete_queue resolver-apostas-queue
            var mainQueueArguments = new Dictionary<string, object?>
            {
                ["x-max-priority"] = MaxPriority
            };

            try
            {
                await channel.QueueDeclareAsync(
                    queue: MainQueue,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: mainQueueArguments,
                    cancellationToken: cancellationToken);
            }
            catch (OperationInterruptedException ex)
                when (ex.ShutdownReason?.ReplyCode == 406)
            {
                throw new InvalidOperationException(
                    $"MIGRAÇÃO NECESSÁRIA (uma vez): A fila '{MainQueue}' existe sem " +
                    $"suporte a prioridades. Apague-a manualmente via RabbitMQ Management UI " +
                    $"(http://localhost:15672 → Queues → {MainQueue} → Delete) " +
                    $"ou execute: rabbitmqctl delete_queue {MainQueue} — " +
                    $"depois reinicie o worker. Sem perda de dados se a fila estiver vazia.",
                    ex);
            }

            await channel.QueueBindAsync(
                queue: MainQueue,
                exchange: MainExchange,
                routingKey: MainRoutingKey,
                cancellationToken: cancellationToken);

            await channel.ExchangeDeclareAsync(
                exchange: RetryExchange,
                type: ExchangeType.Direct,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

            var retryArguments = new Dictionary<string, object?>
            {
                ["x-message-ttl"] = retryTtlMs,
                ["x-dead-letter-exchange"] = MainExchange,
                ["x-dead-letter-routing-key"] = MainRoutingKey
            };

            await channel.QueueDeclareAsync(
                queue: RetryQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: retryArguments,
                cancellationToken: cancellationToken);

            await channel.QueueBindAsync(
                queue: RetryQueue,
                exchange: RetryExchange,
                routingKey: RetryRoutingKey,
                cancellationToken: cancellationToken);

            await channel.ExchangeDeclareAsync(
                exchange: DeadLetterExchange,
                type: ExchangeType.Direct,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

            await channel.QueueDeclareAsync(
                queue: DeadLetterQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

            await channel.QueueBindAsync(
                queue: DeadLetterQueue,
                exchange: DeadLetterExchange,
                routingKey: DeadLetterRoutingKey,
                cancellationToken: cancellationToken);
        }
    }
}
