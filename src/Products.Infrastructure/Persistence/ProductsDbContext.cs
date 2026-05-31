using Microsoft.EntityFrameworkCore;
using Products.Domain.Entities;

namespace Products.Infrastructure.Persistence;

public sealed class ProductsDbContext : DbContext
{
    public ProductsDbContext(DbContextOptions<ProductsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    public DbSet<AppUser> Users => Set<AppUser>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(product => product.Id);
            entity.Property(product => product.Name).HasMaxLength(160).IsRequired();
            entity.Property(product => product.Description).HasMaxLength(1000);
            entity.Property(product => product.Colour).HasMaxLength(80).IsRequired();
            entity.Property(product => product.Price).HasPrecision(18, 2);
            entity.Property(product => product.DeletedBy).HasMaxLength(120);
            entity.HasIndex(product => product.Colour);
            entity.HasIndex(product => product.IsDeleted);
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Username).HasMaxLength(120).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(240).IsRequired();
            entity.Property(user => user.PasswordHash).IsRequired();
            entity.Property(user => user.Role).HasMaxLength(80).IsRequired();
            entity.Property(user => user.SecurityStamp).HasMaxLength(64).IsRequired();
            entity.Property(user => user.RefreshTokenHash).HasMaxLength(128);
            entity.Property(user => user.PasswordResetTokenHash).HasMaxLength(128);
            entity.HasIndex(user => user.Username).IsUnique();
            entity.HasIndex(user => user.Email).IsUnique();
            entity.HasIndex(user => user.RefreshTokenHash).IsUnique();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(auditLog => auditLog.Id);
            entity.Property(auditLog => auditLog.EventType).HasMaxLength(120).IsRequired();
            entity.Property(auditLog => auditLog.EntityName).HasMaxLength(120).IsRequired();
            entity.Property(auditLog => auditLog.EntityId).HasMaxLength(120);
            entity.Property(auditLog => auditLog.Actor).HasMaxLength(120);
            entity.Property(auditLog => auditLog.Summary).HasMaxLength(1000);
            entity.Property(auditLog => auditLog.IpAddress).HasMaxLength(80);
            entity.HasIndex(auditLog => auditLog.EventType);
            entity.HasIndex(auditLog => auditLog.Actor);
            entity.HasIndex(auditLog => auditLog.EntityName);
            entity.HasIndex(auditLog => auditLog.CreatedAt);
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(message => message.Id);
            entity.Property(message => message.EventType).HasMaxLength(160).IsRequired();
            entity.Property(message => message.AggregateType).HasMaxLength(120).IsRequired();
            entity.Property(message => message.AggregateId).HasMaxLength(120).IsRequired();
            entity.Property(message => message.Payload).IsRequired();
            entity.Property(message => message.LastError).HasMaxLength(1000);
            entity.HasIndex(message => message.EventType);
            entity.HasIndex(message => message.AggregateId);
            entity.HasIndex(message => message.ProcessedAt);
            entity.HasIndex(message => message.OccurredAt);
        });
    }
}
