using Products.Domain.Entities;

namespace Products.Domain.Repositories;

public interface IOutboxRepository
{
    Task<OutboxMessage> AddAsync(OutboxMessage message, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken cancellationToken = default);

    Task MarkPublishedAsync(OutboxMessage message, CancellationToken cancellationToken = default);

    Task MarkFailedAsync(OutboxMessage message, string error, CancellationToken cancellationToken = default);
}
