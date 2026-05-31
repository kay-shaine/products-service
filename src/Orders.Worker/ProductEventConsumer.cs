using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Orders.Worker;

public sealed class ProductEventConsumer : BackgroundService
{
    private readonly ILogger<ProductEventConsumer> _logger;
    private readonly EventBusOptions _options;
    private IModel? _channel;
    private IConnection? _connection;

    public ProductEventConsumer(IOptions<EventBusOptions> options, ILogger<ProductEventConsumer> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public override Task StartAsync(CancellationToken cancellationToken)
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

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(_options.ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
        _channel.QueueDeclare(_options.QueueName, durable: true, exclusive: false, autoDelete: false);

        foreach (var routingKey in _options.RoutingKeys)
        {
            _channel.QueueBind(_options.QueueName, _options.ExchangeName, routingKey);
        }

        _logger.LogInformation(
            "Orders consumer subscribed to {ExchangeName}/{QueueName}",
            _options.ExchangeName,
            _options.QueueName);

        return base.StartAsync(cancellationToken);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_channel is null)
        {
            throw new InvalidOperationException("RabbitMQ channel has not been initialized.");
        }

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += HandleMessageAsync;
        _channel.BasicConsume(_options.QueueName, autoAck: false, consumer);

        return Task.CompletedTask;
    }

    private Task HandleMessageAsync(object sender, BasicDeliverEventArgs eventArgs)
    {
        if (_channel is null)
        {
            return Task.CompletedTask;
        }

        try
        {
            var payload = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
            using var document = JsonDocument.Parse(payload);
            var productId = document.RootElement.GetProperty("Id").GetGuid();
            var productName = document.RootElement.GetProperty("Name").GetString();

            _logger.LogInformation(
                "Orders consumed {RoutingKey} for product {ProductId} ({ProductName})",
                eventArgs.RoutingKey,
                productId,
                productName);

            _channel.BasicAck(eventArgs.DeliveryTag, multiple: false);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Orders consumer failed to process product event {RoutingKey}", eventArgs.RoutingKey);
            _channel.BasicNack(eventArgs.DeliveryTag, multiple: false, requeue: true);
        }

        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
