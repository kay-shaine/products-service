using Products.Application.DTOs;

namespace Products.Application.Interfaces;

public interface IProductService
{
    Task<ProductResponse> CreateAsync(CreateProductRequest request, string? actor = null, string? ipAddress = null, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, string? actor = null, string? ipAddress = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductResponse>> GetAllAsync(string? colour, CancellationToken cancellationToken = default);

    Task<PagedResponse<ProductResponse>> SearchAsync(ProductQueryRequest request, CancellationToken cancellationToken = default);

    Task<ProductResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductResponse>> GetByColourAsync(string colour, CancellationToken cancellationToken = default);

    Task<ProductStatsResponse> GetStatsAsync(CancellationToken cancellationToken = default);

    Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, string? actor = null, string? ipAddress = null, CancellationToken cancellationToken = default);
}
