using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Products.Application.DTOs;
using Products.Domain.Entities;
using Products.Domain.Repositories;
using Products.Infrastructure.Authentication;
using Products.Infrastructure.Options;

namespace Products.Tests.Unit;

public sealed class AuthServiceTests
{
    private static readonly JwtOptions Options = new()
    {
        Issuer = "ProductsService.Tests",
        Audience = "ProductsService.Tests",
        Secret = "test-secret-key-that-is-long-enough-for-hs256",
        ExpiryMinutes = 30
    };

    [Fact]
    public async Task LoginAsync_Should_Return_Token_For_Valid_Credentials()
    {
        var repository = new Mock<IUserRepository>();
        var auditRepository = CreateAuditRepository();
        repository
            .Setup(repo => repo.GetByUsernameAsync("admin", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppUser
            {
                Id = Guid.NewGuid(),
                Username = "admin",
                Role = "Administrator",
                SecurityStamp = Guid.NewGuid().ToString("N"),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!")
            });

        var service = new JwtAuthService(repository.Object, auditRepository.Object, Microsoft.Extensions.Options.Options.Create(Options), NullLogger<JwtAuthService>.Instance);

        var result = await service.LoginAsync(new LoginRequest("admin", "Password123!"));

        result.Should().NotBeNull();
        result!.Token.Should().NotBeNullOrWhiteSpace();
        result.Username.Should().Be("admin");
    }

    [Fact]
    public async Task LoginAsync_Should_Return_Null_For_Invalid_Credentials()
    {
        var repository = new Mock<IUserRepository>();
        var auditRepository = CreateAuditRepository();
        repository
            .Setup(repo => repo.GetByUsernameAsync("admin", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppUser
            {
                Id = Guid.NewGuid(),
                Username = "admin",
                Role = "Administrator",
                SecurityStamp = Guid.NewGuid().ToString("N"),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!")
            });

        var service = new JwtAuthService(repository.Object, auditRepository.Object, Microsoft.Extensions.Options.Options.Create(Options), NullLogger<JwtAuthService>.Instance);

        var result = await service.LoginAsync(new LoginRequest("admin", "wrong"));

        result.Should().BeNull();
    }

    private static Mock<IAuditRepository> CreateAuditRepository()
    {
        var auditRepository = new Mock<IAuditRepository>();
        auditRepository
            .Setup(repo => repo.AddAsync(It.IsAny<AuditLog>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AuditLog auditLog, CancellationToken _) => auditLog);

        return auditRepository;
    }
}
