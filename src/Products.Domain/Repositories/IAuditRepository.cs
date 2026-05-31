using Products.Domain.Entities;

namespace Products.Domain.Repositories;

public interface IAuditRepository
{
    Task<AuditLog> AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> SearchAsync(
        string? eventType,
        string? actor,
        string? entityName,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
