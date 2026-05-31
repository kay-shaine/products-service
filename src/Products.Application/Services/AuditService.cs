using AutoMapper;
using Products.Application.DTOs;
using Products.Application.Interfaces;
using Products.Domain.Repositories;

namespace Products.Application.Services;

public sealed class AuditService : IAuditService
{
    private readonly IAuditRepository _auditRepository;
    private readonly IMapper _mapper;

    public AuditService(IAuditRepository auditRepository, IMapper mapper)
    {
        _auditRepository = auditRepository;
        _mapper = mapper;
    }

    public async Task<PagedResponse<AuditLogResponse>> SearchAsync(AuditLogQueryRequest request, CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(request.PageNumber, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var (items, totalCount) = await _auditRepository.SearchAsync(
            request.EventType,
            request.Actor,
            request.EntityName,
            pageNumber,
            pageSize,
            cancellationToken);

        return new PagedResponse<AuditLogResponse>(
            _mapper.Map<IReadOnlyList<AuditLogResponse>>(items),
            pageNumber,
            pageSize,
            totalCount,
            (int)Math.Ceiling(totalCount / (double)pageSize));
    }
}
