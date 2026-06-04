using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PlataformaResultados.Application.Abstractions.Games;
using PlataformaResultados.Domain.Entities;

namespace PlataformaResultados.Infrastructure.Messaging;

public sealed class KafkaGameEventPublisher : IGameEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaGameEventPublisher> _logger;
    private readonly string _topic;
    private readonly string _topic1;

    public KafkaGameEventPublisher(
        IConfiguration configuration,
        ILogger<KafkaGameEventPublisher> logger)
    {
        _logger = logger;

        var bootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:29092";
        _topic = configuration["Kafka:TopicJogos"] ?? "betstrike.jogos.live";

        var config = new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true
        };

        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public Task PublishCreatedAsync(
        Game game,
        string competicao,
        CancellationToken cancellationToken = default)
    {
        return PublishAsync(BuildMessage("jogo.criado", game, competicao), cancellationToken);
    }

    public Task PublishUpdatedAsync(
        Game game,
        string competicao,
        CancellationToken cancellationToken = default)
    {
        return PublishAsync(BuildMessage("jogo.atualizado", game, competicao), cancellationToken);
    }

    public Task PublishFinishedAsync(
        Game game,
        string competicao,
        CancellationToken cancellationToken = default)
    {
        return PublishAsync(BuildMessage("jogo.finalizado", game, competicao), cancellationToken);
    }

    private async Task PublishAsync(
        GameEventMessage message,
        CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(message);

        var kafkaMessage = new Message<string, string>
        {
            Key = message.CodigoJogo,
            Value = json
        };

        var result = await _producer.ProduceAsync(_topic, kafkaMessage, cancellationToken);

        _logger.LogInformation(
            "Evento Kafka publicado. Topic={Topic}, Partition={Partition}, Offset={Offset}, TipoEvento={TipoEvento}, CodigoJogo={CodigoJogo}",
            result.Topic,
            result.Partition.Value,
            result.Offset.Value,
            message.TipoEvento,
            message.CodigoJogo);
    }

    private static GameEventMessage BuildMessage(
        string tipoEvento,
        Game game,
        string competicao)
    {
        return new GameEventMessage
        {
            EventId = Guid.NewGuid(),
            EventVersion = 1,
            Source = "plataforma-resultados",
            TipoEvento = tipoEvento,
            CodigoJogo = game.CodigoJogo,
            DataHora = game.DataJogo.ToDateTime(game.HoraInicio),
            EquipaCasa = game.EquipaCasa,
            EquipaFora = game.EquipaFora,
            Competicao = competicao,
            Estado = (int)game.Estado,
            GolosCasa = game.GolosCasa,
            GolosFora = game.GolosFora,
            Timestamp = DateTime.UtcNow
        };
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }


    private sealed class GameEventMessage
    {
        public Guid EventId { get; set; }
        public int EventVersion { get; set; }
        public string Source { get; set; } = string.Empty;
        public string TipoEvento { get; set; } = string.Empty;
        public string CodigoJogo { get; set; } = string.Empty;
        public DateTime DataHora { get; set; }
        public string EquipaCasa { get; set; } = string.Empty;
        public string EquipaFora { get; set; } = string.Empty;
        public string Competicao { get; set; } = string.Empty;
        public int Estado { get; set; }
        public int GolosCasa { get; set; }
        public int GolosFora { get; set; }
        public DateTime Timestamp { get; set; }
    }
}