namespace Products.Application.DTOs;

public sealed record CreateProductRequest(
    string Name,
    string Description,
    string Colour,
    decimal Price,
    int Quantity);

public sealed record UpdateProductRequest(
    string Name,
    string Description,
    string Colour,
    decimal Price,
    int Quantity);

public sealed record ProductQueryRequest(
    string? Colour,
    string? Search,
    string? SortBy,
    string? SortDirection,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string Description,
    string Colour,
    decimal Price,
    int Quantity,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    bool IsDeleted);

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages)
{
    public bool HasPreviousPage => PageNumber > 1;

    public bool HasNextPage => PageNumber < TotalPages;
}

public sealed record ProductStatsResponse(
    int TotalProducts,
    int TotalQuantity,
    decimal TotalInventoryValue,
    int LowStockProducts,
    int OutOfStockProducts,
    int DistinctColours);

public sealed record AuditLogQueryRequest(
    string? EventType,
    string? Actor,
    string? EntityName,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record AuditLogResponse(
    Guid Id,
    string EventType,
    string EntityName,
    string? EntityId,
    string? Actor,
    string? Summary,
    string? IpAddress,
    DateTime CreatedAt);
