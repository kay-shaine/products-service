using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Products.Infrastructure.Persistence;

#nullable disable

namespace Products.Infrastructure.Migrations
{
    [DbContext(typeof(ProductsDbContext))]
    partial class ProductsDbContextModelSnapshot : ModelSnapshot
    {
        protected override void BuildModel(ModelBuilder modelBuilder)
        {
            modelBuilder.HasAnnotation("ProductVersion", "8.0.23");

            modelBuilder.Entity("Products.Domain.Entities.AuditLog", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("TEXT");

                b.Property<string>("Actor")
                    .HasMaxLength(120)
                    .HasColumnType("TEXT");

                b.Property<DateTime>("CreatedAt")
                    .HasColumnType("TEXT");

                b.Property<string>("EntityId")
                    .HasMaxLength(120)
                    .HasColumnType("TEXT");

                b.Property<string>("EntityName")
                    .IsRequired()
                    .HasMaxLength(120)
                    .HasColumnType("TEXT");

                b.Property<string>("EventType")
                    .IsRequired()
                    .HasMaxLength(120)
                    .HasColumnType("TEXT");

                b.Property<string>("IpAddress")
                    .HasMaxLength(80)
                    .HasColumnType("TEXT");

                b.Property<string>("Summary")
                    .HasMaxLength(1000)
                    .HasColumnType("TEXT");

                b.HasKey("Id");
                b.HasIndex("Actor");
                b.HasIndex("CreatedAt");
                b.HasIndex("EntityName");
                b.HasIndex("EventType");
                b.ToTable("AuditLogs");
            });

            modelBuilder.Entity("Products.Domain.Entities.AppUser", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("TEXT");

                b.Property<DateTime>("CreatedAt")
                    .HasColumnType("TEXT");

                b.Property<string>("Email")
                    .IsRequired()
                    .HasMaxLength(240)
                    .HasColumnType("TEXT");

                b.Property<int>("FailedLoginAttempts")
                    .HasColumnType("INTEGER");

                b.Property<DateTime?>("LastLoginAt")
                    .HasColumnType("TEXT");

                b.Property<DateTime?>("LockoutEndAt")
                    .HasColumnType("TEXT");

                b.Property<DateTime?>("PasswordChangedAt")
                    .HasColumnType("TEXT");

                b.Property<string>("PasswordHash")
                    .IsRequired()
                    .HasColumnType("TEXT");

                b.Property<DateTime?>("PasswordResetTokenExpiresAt")
                    .HasColumnType("TEXT");

                b.Property<string>("PasswordResetTokenHash")
                    .HasMaxLength(128)
                    .HasColumnType("TEXT");

                b.Property<DateTime?>("PasswordResetTokenUsedAt")
                    .HasColumnType("TEXT");

                b.Property<DateTime?>("RefreshTokenExpiresAt")
                    .HasColumnType("TEXT");

                b.Property<string>("RefreshTokenHash")
                    .HasMaxLength(128)
                    .HasColumnType("TEXT");

                b.Property<DateTime?>("RefreshTokenRevokedAt")
                    .HasColumnType("TEXT");

                b.Property<string>("Role")
                    .IsRequired()
                    .HasMaxLength(80)
                    .HasColumnType("TEXT");

                b.Property<string>("SecurityStamp")
                    .IsRequired()
                    .HasMaxLength(64)
                    .HasColumnType("TEXT");

                b.Property<string>("Username")
                    .IsRequired()
                    .HasMaxLength(120)
                    .HasColumnType("TEXT");

                b.HasKey("Id");
                b.HasIndex("Email").IsUnique();
                b.HasIndex("RefreshTokenHash").IsUnique();
                b.HasIndex("Username").IsUnique();
                b.ToTable("Users");
            });

            modelBuilder.Entity("Products.Domain.Entities.OutboxMessage", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("TEXT");

                b.Property<string>("AggregateId")
                    .IsRequired()
                    .HasMaxLength(120)
                    .HasColumnType("TEXT");

                b.Property<string>("AggregateType")
                    .IsRequired()
                    .HasMaxLength(120)
                    .HasColumnType("TEXT");

                b.Property<string>("EventType")
                    .IsRequired()
                    .HasMaxLength(160)
                    .HasColumnType("TEXT");

                b.Property<string>("LastError")
                    .HasMaxLength(1000)
                    .HasColumnType("TEXT");

                b.Property<DateTime>("OccurredAt")
                    .HasColumnType("TEXT");

                b.Property<string>("Payload")
                    .IsRequired()
                    .HasColumnType("TEXT");

                b.Property<DateTime?>("ProcessedAt")
                    .HasColumnType("TEXT");

                b.Property<int>("RetryCount")
                    .HasColumnType("INTEGER");

                b.HasKey("Id");
                b.HasIndex("AggregateId");
                b.HasIndex("EventType");
                b.HasIndex("OccurredAt");
                b.HasIndex("ProcessedAt");
                b.ToTable("OutboxMessages");
            });

            modelBuilder.Entity("Products.Domain.Entities.Product", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("TEXT");

                b.Property<string>("Colour")
                    .IsRequired()
                    .HasMaxLength(80)
                    .HasColumnType("TEXT");

                b.Property<DateTime>("CreatedAt")
                    .HasColumnType("TEXT");

                b.Property<DateTime?>("DeletedAt")
                    .HasColumnType("TEXT");

                b.Property<string>("DeletedBy")
                    .HasMaxLength(120)
                    .HasColumnType("TEXT");

                b.Property<string>("Description")
                    .IsRequired()
                    .HasMaxLength(1000)
                    .HasColumnType("TEXT");

                b.Property<bool>("IsDeleted")
                    .HasColumnType("INTEGER");

                b.Property<string>("Name")
                    .IsRequired()
                    .HasMaxLength(160)
                    .HasColumnType("TEXT");

                b.Property<decimal>("Price")
                    .HasPrecision(18, 2)
                    .HasColumnType("TEXT");

                b.Property<int>("Quantity")
                    .HasColumnType("INTEGER");

                b.Property<DateTime>("UpdatedAt")
                    .HasColumnType("TEXT");

                b.HasKey("Id");
                b.HasIndex("Colour");
                b.HasIndex("IsDeleted");
                b.ToTable("Products");
            });
        }
    }
}
