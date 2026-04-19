using System.Text;
using System.Text.Json;
using PlataformaResultados.Application.Abstractions.Games;
using PlataformaResultados.Domain.Entities;
using RabbitMQ.Client;

namespace PlataformaResultados.Infrastructure.Messaging;

public sealed class RabbitMqGameEventPublisher : IGameEventPublisher
{
    private const string ExchangeName = "betstrike.jogos";
    private readonly IConnectionFactory _connectionFactory;

    public RabbitMqGameEventPublisher(IConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public Task PublishCreatedAsync(
        Game game, 
        string competicao, 
        CancellationToken cancellationToken = default)
        => PublishAsync(
            BuildMessage("jogo.criado", game, competicao), cancellationToken);

    public Task PublishUpdatedAsync(
        Game game, 
        string competicao, 
        CancellationToken cancellationToken = default)
        => PublishAsync(
            BuildMessage("jogo.atualizado", game, competicao), cancellationToken);

    public Task PublishFinishedAsync(
        Game game, 
        string competicao, 
        CancellationToken cancellationToken = default)
        => PublishAsync(
            BuildMessage("jogo.finalizado", game, competicao), cancellationToken);

    private async Task PublishAsync(
        GameEventMessage message, 
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory
            .CreateConnectionAsync(cancellationToken);
        await using var channel = await connection
            .CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: ExchangeName,
            type: ExchangeType.Fanout,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

        var properties = new BasicProperties
        {
            Persistent = true
        };

        await channel.BasicPublishAsync(
            exchange: ExchangeName,
            routingKey: string.Empty,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }

    private static GameEventMessage BuildMessage(
        string tipoEvento, 
        Game game, 
        string competicao)
    {
        return new GameEventMessage
        {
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

    private sealed class GameEventMessage
    {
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