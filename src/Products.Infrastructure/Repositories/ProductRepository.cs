using Microsoft.EntityFrameworkCore;
using Products.Domain.Entities;
using Products.Domain.Repositories;
using Products.Infrastructure.Persistence;

namespace Products.Infrastructure.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly ProductsDbContext _dbContext;

    public ProductRepository(ProductsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return product;
    }

    public Task<bool> ExistsByNameAsync(string name, Guid? excludingId = null, CancellationToken cancellationToken = default)
    {
        return _dbContext.Products
            .AsNoTracking()
            .AnyAsync(
                product => product.Name.ToLower() == name.ToLower()
                    && !product.IsDeleted
                    && (!excludingId.HasValue || product.Id != excludingId.Value),
                cancellationToken);
    }

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Products.SingleOrDefaultAsync(product => product.Id == id && !product.IsDeleted, cancellationToken);
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .Where(product => !product.IsDeleted)
            .OrderBy(product => product.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Product>> GetByColourAsync(string colour, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .Where(product => !product.IsDeleted && product.Colour.ToLower() == colour.ToLower())
            .OrderBy(product => product.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchAsync(
        string? colour,
        string? search,
        string? sortBy,
        string? sortDirection,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Products
            .AsNoTracking()
            .Where(product => !product.IsDeleted);

        if (!string.IsNullOrWhiteSpace(colour))
        {
            query = query.Where(product => product.Colour.ToLower() == colour.ToLower());
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.ToLower();
            query = query.Where(product =>
                product.Name.ToLower().Contains(normalizedSearch)
                || product.Description.ToLower().Contains(normalizedSearch)
                || product.Colour.ToLower().Contains(normalizedSearch));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        query = ApplySort(query, sortBy, sortDirection);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Product> UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        _dbContext.Products.Update(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return product;
    }

    public async Task SoftDeleteAsync(Product product, string? deletedBy, CancellationToken cancellationToken = default)
    {
        product.IsDeleted = true;
        product.DeletedAt = DateTime.UtcNow;
        product.DeletedBy = deletedBy;
        product.UpdatedAt = DateTime.UtcNow;
        _dbContext.Products.Update(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Product> ApplySort(IQueryable<Product> query, string? sortBy, string? sortDirection)
    {
        var descending = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);

        return (sortBy?.ToLowerInvariant(), descending) switch
        {
            ("colour", true) => query.OrderByDescending(product => product.Colour).ThenBy(product => product.Name),
            ("colour", false) => query.OrderBy(product => product.Colour).ThenBy(product => product.Name),
            ("price", true) => query.OrderByDescending(product => (double)product.Price).ThenBy(product => product.Name),
            ("price", false) => query.OrderBy(product => (double)product.Price).ThenBy(product => product.Name),
            ("quantity", true) => query.OrderByDescending(product => product.Quantity).ThenBy(product => product.Name),
            ("quantity", false) => query.OrderBy(product => product.Quantity).ThenBy(product => product.Name),
            ("createdat", true) => query.OrderByDescending(product => product.CreatedAt),
            ("createdat", false) => query.OrderBy(product => product.CreatedAt),
            ("updatedat", true) => query.OrderByDescending(product => product.UpdatedAt),
            ("updatedat", false) => query.OrderBy(product => product.UpdatedAt),
            (_, true) => query.OrderByDescending(product => product.Name),
            _ => query.OrderBy(product => product.Name)
        };
    }
}
