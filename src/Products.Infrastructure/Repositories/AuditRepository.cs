using Microsoft.EntityFrameworkCore;
using Products.Domain.Entities;
using Products.Domain.Repositories;
using Products.Infrastructure.Persistence;

namespace Products.Infrastructure.Repositories;

public sealed class AuditRepository : IAuditRepository
{
    private readonly ProductsDbContext _dbContext;

    public AuditRepository(ProductsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AuditLog> AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        _dbContext.AuditLogs.Add(auditLog);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return auditLog;
    }

    public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> SearchAsync(
        string? eventType,
        string? actor,
        string? entityName,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(eventType))
        {
            query = query.Where(auditLog => auditLog.EventType.ToLower().Contains(eventType.ToLower()));
        }

        if (!string.IsNullOrWhiteSpace(actor))
        {
            query = query.Where(auditLog => auditLog.Actor != null && auditLog.Actor.ToLower().Contains(actor.ToLower()));
        }

        if (!string.IsNullOrWhiteSpace(entityName))
        {
            query = query.Where(auditLog => auditLog.EntityName.ToLower() == entityName.ToLower());
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(auditLog => auditLog.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
