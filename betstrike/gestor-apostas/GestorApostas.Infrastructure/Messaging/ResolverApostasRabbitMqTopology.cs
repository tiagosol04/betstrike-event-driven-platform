using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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

            await channel.QueueDeclareAsync(
                queue: MainQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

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
