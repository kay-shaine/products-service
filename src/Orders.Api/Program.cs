using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:5173", "http://127.0.0.1:5173"];

        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    });
});

var jwtSecret = builder.Configuration["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt:Secret is required.");
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddSingleton<OrderStore>();
builder.Services.AddSingleton<IIntegrationEventPublisher, IntegrationEventPublisher>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var partitionKey = context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            AutoReplenishment = true,
            PermitLimit = 120,
            QueueLimit = 0,
            Window = TimeSpan.FromMinutes(1)
        });
    });
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Orders API", Version = "v1" });
    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = JwtBearerDefaults.AuthenticationScheme,
        BearerFormat = "JWT",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = JwtBearerDefaults.AuthenticationScheme }
    };
    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, scheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = Array.Empty<string>() });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Orders.Api" })).AllowAnonymous();

var orders = app.MapGroup("/api/orders").RequireAuthorization();

orders.MapGet("/", (OrderStore store) => Results.Ok(store.GetAll()));

orders.MapGet("/{id:guid}", (Guid id, OrderStore store) =>
{
    var order = store.Get(id);
    return order is null ? Results.NotFound() : Results.Ok(order);
});

orders.MapPost("/", async (CreateOrderRequest request, ClaimsPrincipal user, OrderStore store, IIntegrationEventPublisher publisher) =>
{
    if (request.Lines.Count == 0)
    {
        return Results.BadRequest(new { message = "At least one order line is required." });
    }

    var order = store.Create(request, user.Identity?.Name ?? "unknown");
    await publisher.PublishAsync("order.created", order);
    return Results.Created($"/api/orders/{order.Id}", order);
});

orders.MapPatch("/{id:guid}/status", async (Guid id, UpdateOrderStatusRequest request, OrderStore store, IIntegrationEventPublisher publisher) =>
{
    var order = store.UpdateStatus(id, request.Status);
    if (order is null)
    {
        return Results.NotFound();
    }

    await publisher.PublishAsync("order.status.changed", order);
    return Results.Ok(order);
});

app.Run();

public sealed record OrderLineRequest(Guid ProductId, string ProductName, int Quantity, decimal UnitPrice);

public sealed record CreateOrderRequest(string CustomerName, string CustomerEmail, List<OrderLineRequest> Lines);

public sealed record UpdateOrderStatusRequest(string Status);

public sealed record OrderLine(Guid ProductId, string ProductName, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}

public sealed record Order(Guid Id, string OrderNumber, string CustomerName, string CustomerEmail, string Status, DateTimeOffset CreatedAt, string CreatedBy, IReadOnlyList<OrderLine> Lines)
{
    public decimal TotalAmount => Lines.Sum(line => line.LineTotal);
}

public sealed class OrderStore
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public OrderStore()
    {
        var seeded = new[]
        {
            CreateSeed("ORD-1001", "Amina Yusuf", "amina@example.com", "Pending"),
            CreateSeed("ORD-1002", "Daniel Okafor", "daniel@example.com", "Confirmed"),
            CreateSeed("ORD-1003", "Grace Adeyemi", "grace@example.com", "Fulfilled")
        };

        foreach (var order in seeded)
        {
            _orders[order.Id] = order;
        }
    }

    public IReadOnlyCollection<Order> GetAll() => _orders.Values.OrderByDescending(order => order.CreatedAt).ToArray();

    public Order? Get(Guid id) => _orders.TryGetValue(id, out var order) ? order : null;

    public Order Create(CreateOrderRequest request, string createdBy)
    {
        var order = new Order(
            Guid.NewGuid(),
            $"ORD-{Random.Shared.Next(2000, 9999)}",
            request.CustomerName.Trim(),
            request.CustomerEmail.Trim(),
            "Pending",
            DateTimeOffset.UtcNow,
            createdBy,
            request.Lines.Select(line => new OrderLine(line.ProductId, line.ProductName.Trim(), line.Quantity, line.UnitPrice)).ToArray());

        _orders[order.Id] = order;
        return order;
    }

    public Order? UpdateStatus(Guid id, string status)
    {
        if (!_orders.TryGetValue(id, out var existing))
        {
            return null;
        }

        var next = existing with { Status = status.Trim() };
        _orders[id] = next;
        return next;
    }

    private static Order CreateSeed(string number, string customerName, string customerEmail, string status)
    {
        var lines = new[]
        {
            new OrderLine(Guid.NewGuid(), "Inventory Starter Kit", 2, 149.99m),
            new OrderLine(Guid.NewGuid(), "Support Plan", 1, 49.99m)
        };

        return new Order(Guid.NewGuid(), number, customerName, customerEmail, status, DateTimeOffset.UtcNow.AddDays(-Random.Shared.Next(1, 8)), "seed", lines);
    }
}

public interface IIntegrationEventPublisher
{
    Task PublishAsync<T>(string routingKey, T payload, CancellationToken cancellationToken = default);
}

public sealed class IntegrationEventPublisher(IConfiguration configuration, ILogger<IntegrationEventPublisher> logger) : IIntegrationEventPublisher
{
    public Task PublishAsync<T>(string routingKey, T payload, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(configuration["EventBus:Provider"], "RabbitMQ", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation("Integration event {RoutingKey}: {@Payload}", routingKey, payload);
            return Task.CompletedTask;
        }

        var factory = new ConnectionFactory
        {
            HostName = configuration["EventBus:HostName"] ?? "localhost",
            Port = configuration.GetValue("EventBus:Port", 5672),
            VirtualHost = configuration["EventBus:VirtualHost"] ?? "/",
            UserName = configuration["EventBus:Username"] ?? "guest",
            Password = configuration["EventBus:Password"] ?? "guest",
            DispatchConsumersAsync = true
        };

        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();
        var exchangeName = configuration["EventBus:ExchangeName"] ?? "orders.events";
        channel.ExchangeDeclare(exchangeName, configuration["EventBus:ExchangeType"] ?? "topic", durable: true);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));
        var properties = channel.CreateBasicProperties();
        properties.ContentType = "application/json";
        properties.DeliveryMode = 2;
        channel.BasicPublish(exchangeName, routingKey, properties, body);

        return Task.CompletedTask;
    }
}
