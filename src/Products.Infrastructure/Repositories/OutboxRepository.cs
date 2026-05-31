using Microsoft.EntityFrameworkCore;
using Products.Domain.Entities;
using Products.Domain.Repositories;
using Products.Infrastructure.Persistence;

namespace Products.Infrastructure.Repositories;

public sealed class OutboxRepository : IOutboxRepository
{
    private readonly ProductsDbContext _dbContext;

    public OutboxRepository(ProductsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<OutboxMessage> AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        _dbContext.OutboxMessages.Add(message);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return message;
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        return await _dbContext.OutboxMessages
            .Where(message => message.ProcessedAt == null)
            .OrderBy(message => message.OccurredAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkPublishedAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        message.ProcessedAt = DateTime.UtcNow;
        message.LastError = null;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkFailedAsync(OutboxMessage message, string error, CancellationToken cancellationToken = default)
    {
        message.RetryCount++;
        message.LastError = error;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
