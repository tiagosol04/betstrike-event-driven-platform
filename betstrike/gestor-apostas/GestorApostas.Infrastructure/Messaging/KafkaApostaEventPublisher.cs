using Confluent.Kafka;
using GestorApostas.Application.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace GestorApostas.Infrastructure.Messaging
{
    public sealed class KafkaApostaEventPublisher : IApostaEventPublisher
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<KafkaApostaEventPublisher> _logger;

        public KafkaApostaEventPublisher(
            IConfiguration configuration,
            ILogger<KafkaApostaEventPublisher> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task PublishApostaCriadaAsync(
            ApostaCriadaEvent evento,
            CancellationToken cancellationToken = default)
        {
            var kafkaEnabled = _configuration.GetValue<bool>("Kafka:Enabled");

            if (!kafkaEnabled)
            {
                _logger.LogInformation(
                    "Kafka desativado. Evento aposta.criada não publicado. ApostaId={ApostaId}",
                    evento.ApostaId);

                return;
            }

            var bootstrapServers = _configuration["Kafka:BootstrapServers"];

            if (string.IsNullOrWhiteSpace(bootstrapServers))
            {
                _logger.LogWarning(
                    "Kafka BootstrapServers não configurado. Evento aposta.criada não publicado. ApostaId={ApostaId}",
                    evento.ApostaId);

                return;
            }

            var topic = _configuration["Kafka:Topics:Apostas"]
                ?? "betstrike.apostas.events";

            var config = new ProducerConfig
            {
                BootstrapServers = bootstrapServers,
                ClientId = "gestor-apostas-api"
            };

            using var producer = new ProducerBuilder<string, string>(config).Build();

            var json = JsonSerializer.Serialize(evento, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var message = new Message<string, string>
            {
                Key = evento.CodigoJogo,
                Value = json
            };

            var result = await producer.ProduceAsync(
                topic,
                message,
                cancellationToken);

            _logger.LogInformation(
                "Evento aposta.criada publicado no Kafka. Topic={Topic}, Partition={Partition}, Offset={Offset}, ApostaId={ApostaId}, CodigoJogo={CodigoJogo}",
                topic,
                result.Partition.Value,
                result.Offset.Value,
                evento.ApostaId,
                evento.CodigoJogo);
        }
    }
}
