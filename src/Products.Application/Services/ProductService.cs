using AutoMapper;
using System.Text.Json;
using Products.Application.DTOs;
using Products.Application.Exceptions;
using Products.Application.Interfaces;
using Products.Domain.Entities;
using Products.Domain.Repositories;

namespace Products.Application.Services;

public sealed class ProductService : IProductService
{
    private readonly IAuditRepository _auditRepository;
    private readonly IMapper _mapper;
    private readonly IOutboxRepository _outboxRepository;
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository, IAuditRepository auditRepository, IOutboxRepository outboxRepository, IMapper mapper)
    {
        _productRepository = productRepository;
        _auditRepository = auditRepository;
        _outboxRepository = outboxRepository;
        _mapper = mapper;
    }

    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, string? actor = null, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        if (await _productRepository.ExistsByNameAsync(request.Name, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"A product named '{request.Name}' already exists.");
        }

        var now = DateTime.UtcNow;
        var product = _mapper.Map<Product>(request);
        product.Id = Guid.NewGuid();
        product.CreatedAt = now;
        product.UpdatedAt = now;

        var created = await _productRepository.AddAsync(product, cancellationToken);
        await AddAuditAsync("ProductCreated", "Product", created.Id.ToString(), actor, $"Created product '{created.Name}'.", ipAddress, cancellationToken);
        await AddProductEventAsync("products.product-created.v1", created, cancellationToken);
        return _mapper.Map<ProductResponse>(created);
    }

    public async Task DeleteAsync(Guid id, string? actor = null, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product '{id}' was not found.");

        await _productRepository.SoftDeleteAsync(product, actor, cancellationToken);
        await AddAuditAsync("ProductDeleted", "Product", product.Id.ToString(), actor, $"Soft-deleted product '{product.Name}'.", ipAddress, cancellationToken);
        await AddProductEventAsync("products.product-deleted.v1", product, cancellationToken);
    }

    public async Task<IReadOnlyList<ProductResponse>> GetAllAsync(string? colour, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(colour))
        {
            return await GetByColourAsync(colour, cancellationToken);
        }

        var products = await _productRepository.GetAllAsync(cancellationToken);
        return _mapper.Map<IReadOnlyList<ProductResponse>>(products);
    }

    public async Task<PagedResponse<ProductResponse>> SearchAsync(ProductQueryRequest request, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _productRepository.SearchAsync(
            request.Colour,
            request.Search,
            request.SortBy,
            request.SortDirection,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize);
        return new PagedResponse<ProductResponse>(
            _mapper.Map<IReadOnlyList<ProductResponse>>(items),
            request.PageNumber,
            request.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<ProductResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product '{id}' was not found.");

        return _mapper.Map<ProductResponse>(product);
    }

    public async Task<IReadOnlyList<ProductResponse>> GetByColourAsync(string colour, CancellationToken cancellationToken = default)
    {
        var products = await _productRepository.GetByColourAsync(colour, cancellationToken);
        return _mapper.Map<IReadOnlyList<ProductResponse>>(products);
    }

    public async Task<ProductStatsResponse> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var products = await _productRepository.GetAllAsync(cancellationToken);
        return new ProductStatsResponse(
            TotalProducts: products.Count,
            TotalQuantity: products.Sum(product => product.Quantity),
            TotalInventoryValue: products.Sum(product => product.Price * product.Quantity),
            LowStockProducts: products.Count(product => product.Quantity is > 0 and <= 10),
            OutOfStockProducts: products.Count(product => product.Quantity == 0),
            DistinctColours: products.Select(product => product.Colour).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    public async Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, string? actor = null, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product '{id}' was not found.");

        if (await _productRepository.ExistsByNameAsync(request.Name, id, cancellationToken))
        {
            throw new ConflictException($"A product named '{request.Name}' already exists.");
        }

        product.Name = request.Name;
        product.Description = request.Description;
        product.Colour = request.Colour;
        product.Price = request.Price;
        product.Quantity = request.Quantity;
        product.UpdatedAt = DateTime.UtcNow;

        var updated = await _productRepository.UpdateAsync(product, cancellationToken);
        await AddAuditAsync("ProductUpdated", "Product", updated.Id.ToString(), actor, $"Updated product '{updated.Name}'.", ipAddress, cancellationToken);
        await AddProductEventAsync("products.product-updated.v1", updated, cancellationToken);
        return _mapper.Map<ProductResponse>(updated);
    }

    private Task AddAuditAsync(
        string eventType,
        string entityName,
        string? entityId,
        string? actor,
        string summary,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        return _auditRepository.AddAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            EntityName = entityName,
            EntityId = entityId,
            Actor = string.IsNullOrWhiteSpace(actor) ? "system" : actor,
            Summary = summary,
            IpAddress = ipAddress,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);
    }

    private Task AddProductEventAsync(string eventType, Product product, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(new
        {
            product.Id,
            product.Name,
            product.Description,
            product.Colour,
            product.Price,
            product.Quantity,
            product.CreatedAt,
            product.UpdatedAt,
            product.IsDeleted,
            product.DeletedAt
        });

        return _outboxRepository.AddAsync(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            AggregateType = "Product",
            AggregateId = product.Id.ToString(),
            Payload = payload,
            OccurredAt = DateTime.UtcNow
        }, cancellationToken);
    }
}
