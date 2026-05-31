using Products.Domain.Entities;

namespace Products.Infrastructure.Messaging;

public interface IEventBus
{
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}
