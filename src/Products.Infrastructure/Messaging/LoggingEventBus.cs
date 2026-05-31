using Microsoft.Extensions.Logging;
using Products.Domain.Entities;

namespace Products.Infrastructure.Messaging;

public sealed class LoggingEventBus : IEventBus
{
    private readonly ILogger<LoggingEventBus> _logger;

    public LoggingEventBus(ILogger<LoggingEventBus> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Published integration event {EventType} for {AggregateType}/{AggregateId}: {Payload}",
            message.EventType,
            message.AggregateType,
            message.AggregateId,
            message.Payload);

        return Task.CompletedTask;
    }
}
