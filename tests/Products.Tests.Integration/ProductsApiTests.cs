using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Products.Application.DTOs;
using Products.Domain.Entities;
using Products.Infrastructure.Persistence;

namespace Products.Tests.Integration;

public sealed class ProductsApiTests : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client;
    private readonly ProductsApiFactory _factory;

    public ProductsApiTests(ProductsApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_Should_Return_Ok()
    {
        var response = await _client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Should().ContainKey("X-Content-Type-Options");
        response.Headers.GetValues("X-Content-Type-Options").Should().Contain("nosniff");
    }

    [Fact]
    public async Task Products_Should_Return_Unauthorized_Without_Token()
    {
        var response = await _client.GetAsync("/api/products");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_Should_Return_Jwt_Token()
    {
        var login = await LoginResponseAsync();

        login.Token.Should().NotBeNullOrWhiteSpace();
        login.RefreshToken.Should().NotBeNullOrWhiteSpace();
        login.Role.Should().Be("Administrator");
    }

    [Fact]
    public async Task Refresh_Should_Return_New_Jwt_Token()
    {
        var login = await LoginResponseAsync();

        var response = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest(login.RefreshToken));
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var refreshed = await response.Content.ReadFromJsonAsync<LoginResponse>();
        refreshed!.Token.Should().NotBeNullOrWhiteSpace();
        refreshed.RefreshToken.Should().NotBe(login.RefreshToken);
    }

    [Fact]
    public async Task Refresh_Should_Reject_Reused_Rotated_Token()
    {
        var username = $"refresh-user-{Guid.NewGuid():N}";
        await CreateUserAsync(username, $"{username}@products.local", "Password123!", "Administrator");
        var login = await LoginResponseAsync(username, "Password123!");

        var firstRefresh = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest(login.RefreshToken));
        firstRefresh.StatusCode.Should().Be(HttpStatusCode.OK);

        var reusedRefresh = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest(login.RefreshToken));
        reusedRefresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_Should_Return_Authenticated_User()
    {
        await AuthorizeAsync();

        var response = await _client.GetFromJsonAsync<AuthenticatedUserResponse>("/api/auth/me");

        response.Should().NotBeNull();
        response!.Username.Should().Be("admin");
        response.Role.Should().Be("Administrator");
    }

    [Fact]
    public async Task ForgotPassword_Should_Return_Generic_Response()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest("admin@products.local"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var payload = await response.Content.ReadFromJsonAsync<ForgotPasswordResponse>();
        payload!.Message.Should().Contain("If the account exists");
        payload.ResetToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task ResetPassword_Should_Update_Password_And_Clear_Reset_Token()
    {
        var username = $"reset-user-{Guid.NewGuid():N}";
        var email = $"{username}@products.local";
        await CreateUserAsync(username, email, "Password123!", "Administrator");

        var forgotResponse = await _client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest(email));
        var forgotPayload = await forgotResponse.Content.ReadFromJsonAsync<ForgotPasswordResponse>();

        var resetResponse = await _client.PostAsJsonAsync("/api/auth/reset-password", new ResetPasswordRequest(email, forgotPayload!.ResetToken!, "BetterPassword123!"));
        resetResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var oldLogin = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, "Password123!"));
        oldLogin.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var newLogin = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, "BetterPassword123!"));
        newLogin.StatusCode.Should().Be(HttpStatusCode.OK);

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        var user = await dbContext.Users.SingleAsync(user => user.Username == username);
        user.PasswordResetTokenHash.Should().BeNull();
        user.RefreshTokenHash.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Login_Should_Lock_Account_After_Repeated_Failures()
    {
        var username = $"lock-user-{Guid.NewGuid():N}";
        await CreateUserAsync(username, $"{username}@products.local", "Password123!", "Administrator");

        for (var index = 0; index < 5; index++)
        {
            var failedResponse = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, "wrong-password"));
            failedResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        var validPasswordResponse = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, "Password123!"));
        validPasswordResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        var user = await dbContext.Users.SingleAsync(user => user.Username == username);
        user.LockoutEndAt.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task ChangePassword_Should_Reject_Wrong_Current_Password()
    {
        await AuthorizeAsync();

        var response = await _client.PostAsJsonAsync("/api/auth/change-password", new ChangePasswordRequest("wrong", "NewPassword123!"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Product_Creation_And_Retrieval_Should_Succeed()
    {
        await AuthorizeAsync();
        var request = new CreateProductRequest("Desk Lamp", "LED work lamp", "White", 32.75m, 15);

        var createResponse = await _client.PostAsJsonAsync("/api/products", request);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var products = await _client.GetFromJsonAsync<List<ProductResponse>>("/api/products");
        products.Should().NotBeNull();
        products!.Should().Contain(product => product.Name == "Desk Lamp");
    }

    [Fact]
    public async Task Admin_Product_Endpoints_Should_Reject_Non_Admin_User()
    {
        var username = $"standard-user-{Guid.NewGuid():N}";
        await CreateUserAsync(username, $"{username}@products.local", "Password123!", "User");
        var login = await LoginResponseAsync(username, "Password123!");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        var response = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest("Forbidden Product", "Should not be created", "Black", 10m, 1));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Colour_Filtering_Should_Return_Matching_Products()
    {
        await AuthorizeAsync();

        var queryResult = await _client.GetFromJsonAsync<List<ProductResponse>>("/api/products?colour=Red");
        var routeResult = await _client.GetFromJsonAsync<List<ProductResponse>>("/api/products/colour/Red");

        queryResult.Should().NotBeNull();
        routeResult.Should().NotBeNull();
        queryResult!.Should().OnlyContain(product => product.Colour == "Red");
        routeResult!.Should().OnlyContain(product => product.Colour == "Red");
    }

    [Fact]
    public async Task Paged_Search_Should_Return_Metadata()
    {
        await AuthorizeAsync();

        var response = await _client.GetFromJsonAsync<PagedResponse<ProductResponse>>("/api/products/search?sortBy=price&sortDirection=desc&pageNumber=1&pageSize=2");

        response.Should().NotBeNull();
        response!.Items.Should().HaveCountLessThanOrEqualTo(2);
        response.TotalCount.Should().BeGreaterThan(0);
        response.PageNumber.Should().Be(1);
    }

    [Fact]
    public async Task Stats_Should_Return_Inventory_Summary()
    {
        await AuthorizeAsync();

        var response = await _client.GetFromJsonAsync<ProductStatsResponse>("/api/products/stats");

        response.Should().NotBeNull();
        response!.TotalProducts.Should().BeGreaterThan(0);
        response.TotalInventoryValue.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Update_And_Delete_Should_Succeed()
    {
        await AuthorizeAsync();
        var createResponse = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest("Monitor Arm", "Adjustable arm", "Black", 59.99m, 12));
        var created = await createResponse.Content.ReadFromJsonAsync<ProductResponse>();

        var updateResponse = await _client.PutAsJsonAsync($"/api/products/{created!.Id}", new UpdateProductRequest("Monitor Arm Pro", "Adjustable steel arm", "Black", 79.99m, 8));
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ProductResponse>();
        updated!.Name.Should().Be("Monitor Arm Pro");
        updated.Quantity.Should().Be(8);

        var deleteResponse = await _client.DeleteAsync($"/api/products/{created.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getDeletedResponse = await _client.GetAsync($"/api/products/{created.Id}");
        getDeletedResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var searchResponse = await _client.GetFromJsonAsync<PagedResponse<ProductResponse>>($"/api/products/search?search={Uri.EscapeDataString("Monitor Arm Pro")}");
        searchResponse!.Items.Should().NotContain(product => product.Id == created.Id);

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        var deletedProduct = await dbContext.Products.SingleAsync(product => product.Id == created.Id);
        deletedProduct.IsDeleted.Should().BeTrue();
        deletedProduct.DeletedBy.Should().Be("admin");
        deletedProduct.DeletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task AuditLogs_Should_Record_Product_Lifecycle_Events()
    {
        await AuthorizeAsync();
        var createResponse = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest("Audit Clipboard", "Traceable item", "Green", 14.99m, 4));
        var created = await createResponse.Content.ReadFromJsonAsync<ProductResponse>();

        await _client.PutAsJsonAsync($"/api/products/{created!.Id}", new UpdateProductRequest("Audit Clipboard Plus", "Traceable item", "Green", 18.99m, 5));
        await _client.DeleteAsync($"/api/products/{created.Id}");

        var auditLogs = await _client.GetFromJsonAsync<PagedResponse<AuditLogResponse>>("/api/audit-logs?entityName=Product&pageSize=20");

        auditLogs.Should().NotBeNull();
        auditLogs!.Items.Should().Contain(log => log.EventType == "ProductCreated" && log.EntityId == created.Id.ToString());
        auditLogs.Items.Should().Contain(log => log.EventType == "ProductUpdated" && log.Actor == "admin");
        auditLogs.Items.Should().Contain(log => log.EventType == "ProductDeleted" && log.Summary!.Contains("Soft-deleted"));
    }

    [Fact]
    public async Task AuditLogs_Should_Filter_By_Event_Actor_And_Entity()
    {
        await AuthorizeAsync();
        var createResponse = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest($"Filtered Audit {Guid.NewGuid():N}", "Traceable item", "Purple", 11.99m, 6));
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var auditLogs = await _client.GetFromJsonAsync<PagedResponse<AuditLogResponse>>("/api/audit-logs?eventType=ProductCreated&actor=admin&entityName=Product&pageSize=50");

        auditLogs.Should().NotBeNull();
        auditLogs!.Items.Should().NotBeEmpty();
        auditLogs.Items.Should().OnlyContain(log =>
            log.EventType.Contains("ProductCreated", StringComparison.OrdinalIgnoreCase)
            && log.Actor!.Contains("admin", StringComparison.OrdinalIgnoreCase)
            && log.EntityName == "Product");
    }

    [Fact]
    public async Task Product_Lifecycle_Should_Write_Integration_Events_To_Outbox()
    {
        await AuthorizeAsync();
        var productName = $"Evented Product {Guid.NewGuid():N}";

        var createResponse = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest(productName, "Outbox item", "Orange", 29.99m, 9));
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<ProductResponse>();

        await _client.PutAsJsonAsync($"/api/products/{created!.Id}", new UpdateProductRequest($"{productName} Updated", "Outbox item", "Orange", 31.99m, 7));
        await _client.DeleteAsync($"/api/products/{created.Id}");

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        var outboxMessages = await dbContext.OutboxMessages
            .Where(message => message.AggregateId == created.Id.ToString())
            .ToListAsync();

        outboxMessages.Should().Contain(message => message.EventType == "products.product-created.v1");
        outboxMessages.Should().Contain(message => message.EventType == "products.product-updated.v1");
        outboxMessages.Should().Contain(message => message.EventType == "products.product-deleted.v1");
        outboxMessages.Should().OnlyContain(message => message.Payload.Contains(created.Id.ToString()));
    }

    [Fact]
    public async Task Duplicate_Product_Name_Should_Return_Conflict()
    {
        await AuthorizeAsync();

        var response = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest("Classic T-Shirt", "Duplicate", "Red", 12m, 2));
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        problem!.Title.Should().Be("Request conflict");
    }

    private async Task AuthorizeAsync()
    {
        var token = await LoginAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private async Task<string> LoginAsync()
    {
        return (await LoginResponseAsync()).Token;
    }

    private async Task<LoginResponse> LoginResponseAsync()
    {
        return await LoginResponseAsync("admin", "Password123!");
    }

    private async Task<LoginResponse> LoginResponseAsync(string username, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
    }

    private async Task CreateUserAsync(string username, string email, string password, string role)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
        if (await dbContext.Users.AnyAsync(user => user.Username == username || user.Email == email))
        {
            return;
        }

        dbContext.Users.Add(new AppUser
        {
            Id = Guid.NewGuid(),
            Username = username,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = role,
            SecurityStamp = Guid.NewGuid().ToString("N"),
            PasswordChangedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync();
    }
}
