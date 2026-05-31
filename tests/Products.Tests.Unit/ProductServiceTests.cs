using AutoMapper;
using FluentAssertions;
using Moq;
using Products.Application.DTOs;
using Products.Application.Mapping;
using Products.Application.Services;
using Products.Domain.Entities;
using Products.Domain.Repositories;

namespace Products.Tests.Unit;

public sealed class ProductServiceTests
{
    private readonly IMapper _mapper = new MapperConfiguration(configuration => configuration.AddProfile<ProductMappingProfile>()).CreateMapper();

    [Fact]
    public async Task CreateAsync_Should_Create_Product_With_Timestamps()
    {
        var repository = new Mock<IProductRepository>();
        var auditRepository = CreateAuditRepository();
        var outboxRepository = CreateOutboxRepository();
        repository
            .Setup(repo => repo.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product product, CancellationToken _) => product);
        var service = new ProductService(repository.Object, auditRepository.Object, outboxRepository.Object, _mapper);

        var result = await service.CreateAsync(new CreateProductRequest("Bag", "Travel bag", "Black", 40m, 3));

        result.Id.Should().NotBeEmpty();
        result.Name.Should().Be("Bag");
        result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        repository.Verify(repo => repo.AddAsync(It.Is<Product>(product => product.Colour == "Black"), It.IsAny<CancellationToken>()), Times.Once);
        outboxRepository.Verify(repo => repo.AddAsync(It.Is<OutboxMessage>(message => message.EventType == "products.product-created.v1"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_Should_Use_Filter_When_Colour_Is_Provided()
    {
        var repository = new Mock<IProductRepository>();
        var auditRepository = CreateAuditRepository();
        var outboxRepository = CreateOutboxRepository();
        repository
            .Setup(repo => repo.GetByColourAsync("Red", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Product>
            {
                new() { Id = Guid.NewGuid(), Name = "Cap", Colour = "Red", Description = "Cap", Price = 10m, Quantity = 1 }
            });
        var service = new ProductService(repository.Object, auditRepository.Object, outboxRepository.Object, _mapper);

        var result = await service.GetAllAsync("Red");

        result.Should().ContainSingle(product => product.Colour == "Red");
        repository.Verify(repo => repo.GetAllAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetByColourAsync_Should_Return_Filtered_Products()
    {
        var repository = new Mock<IProductRepository>();
        var auditRepository = CreateAuditRepository();
        var outboxRepository = CreateOutboxRepository();
        repository
            .Setup(repo => repo.GetByColourAsync("Blue", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Product>
            {
                new() { Id = Guid.NewGuid(), Name = "Jacket", Colour = "Blue", Description = "Denim", Price = 90m, Quantity = 4 }
            });
        var service = new ProductService(repository.Object, auditRepository.Object, outboxRepository.Object, _mapper);

        var result = await service.GetByColourAsync("Blue");

        result.Should().OnlyContain(product => product.Colour == "Blue");
    }

    private static Mock<IAuditRepository> CreateAuditRepository()
    {
        var auditRepository = new Mock<IAuditRepository>();
        auditRepository
            .Setup(repo => repo.AddAsync(It.IsAny<AuditLog>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AuditLog auditLog, CancellationToken _) => auditLog);

        return auditRepository;
    }

    private static Mock<IOutboxRepository> CreateOutboxRepository()
    {
        var outboxRepository = new Mock<IOutboxRepository>();
        outboxRepository
            .Setup(repo => repo.AddAsync(It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((OutboxMessage message, CancellationToken _) => message);

        return outboxRepository;
    }
}
