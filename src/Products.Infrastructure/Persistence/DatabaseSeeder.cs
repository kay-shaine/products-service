using Microsoft.EntityFrameworkCore;
using Products.Domain.Entities;

namespace Products.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public const string AdminUsername = "admin";
    public const string AdminPassword = "Password123!";

    public static async Task SeedAsync(ProductsDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Users.AnyAsync(cancellationToken))
        {
            dbContext.Users.Add(new AppUser
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Username = AdminUsername,
                Email = "admin@products.local",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(AdminPassword),
                Role = "Administrator",
                SecurityStamp = Guid.NewGuid().ToString("N"),
                PasswordChangedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            });
        }

        if (!await dbContext.Products.AnyAsync(cancellationToken))
        {
            var now = DateTime.UtcNow;
            dbContext.Products.AddRange(
                new Product
                {
                    Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    Name = "Classic T-Shirt",
                    Description = "Soft cotton crew neck t-shirt.",
                    Colour = "Red",
                    Price = 19.99m,
                    Quantity = 100,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new Product
                {
                    Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                    Name = "Denim Jacket",
                    Description = "Mid-weight denim jacket with metal buttons.",
                    Colour = "Blue",
                    Price = 89.99m,
                    Quantity = 35,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new Product
                {
                    Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                    Name = "Running Cap",
                    Description = "Lightweight moisture-wicking cap.",
                    Colour = "Red",
                    Price = 14.50m,
                    Quantity = 80,
                    CreatedAt = now,
                    UpdatedAt = now
                });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
