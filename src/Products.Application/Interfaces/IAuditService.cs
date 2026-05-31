using Products.Application.DTOs;

namespace Products.Application.Interfaces;

public interface IAuditService
{
    Task<PagedResponse<AuditLogResponse>> SearchAsync(AuditLogQueryRequest request, CancellationToken cancellationToken = default);
}
