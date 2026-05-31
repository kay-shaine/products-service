using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Products.Domain.Entities;
using Products.Infrastructure.Options;
using RabbitMQ.Client;

namespace Products.Infrastructure.Messaging;

public sealed class RabbitMqEventBus : IEventBus
{
    private readonly ILogger<RabbitMqEventBus> _logger;
    private readonly EventBusOptions _options;

    public RabbitMqEventBus(IOptions<EventBusOptions> options, ILogger<RabbitMqEventBus> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            VirtualHost = _options.VirtualHost,
            UserName = _options.Username,
            Password = _options.Password,
            DispatchConsumersAsync = true
        };

        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();

        channel.ExchangeDeclare(
            exchange: _options.ExchangeName,
            type: _options.ExchangeType,
            durable: true,
            autoDelete: false);

        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = "application/json";
        properties.MessageId = message.Id.ToString();
        properties.Type = message.EventType;
        properties.Timestamp = new AmqpTimestamp(new DateTimeOffset(message.OccurredAt).ToUnixTimeSeconds());
        properties.Headers = new Dictionary<string, object>
        {
            ["aggregate-type"] = message.AggregateType,
            ["aggregate-id"] = message.AggregateId
        };

        channel.BasicPublish(
            exchange: _options.ExchangeName,
            routingKey: message.EventType,
            mandatory: false,
            basicProperties: properties,
            body: Encoding.UTF8.GetBytes(message.Payload));

        _logger.LogInformation(
            "Published RabbitMQ event {EventType} to exchange {ExchangeName} with routing key {RoutingKey}",
            message.EventType,
            _options.ExchangeName,
            message.EventType);

        return Task.CompletedTask;
    }
}
