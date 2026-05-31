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
builder.Services.AddSingleton<PaymentStore>();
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
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Payments API", Version = "v1" });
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

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Payments.Api" })).AllowAnonymous();

var payments = app.MapGroup("/api/payments").RequireAuthorization();

payments.MapGet("/", (PaymentStore store) => Results.Ok(store.GetAll()));

payments.MapGet("/{id:guid}", (Guid id, PaymentStore store) =>
{
    var payment = store.Get(id);
    return payment is null ? Results.NotFound() : Results.Ok(payment);
});

payments.MapPost("/", async (CreatePaymentRequest request, ClaimsPrincipal user, PaymentStore store, IIntegrationEventPublisher publisher) =>
{
    if (request.Amount <= 0)
    {
        return Results.BadRequest(new { message = "Payment amount must be greater than zero." });
    }

    var payment = store.Create(request, user.Identity?.Name ?? "unknown");
    await publisher.PublishAsync("payment.created", payment);
    return Results.Created($"/api/payments/{payment.Id}", payment);
});

payments.MapPatch("/{id:guid}/status", async (Guid id, UpdatePaymentStatusRequest request, PaymentStore store, IIntegrationEventPublisher publisher) =>
{
    var payment = store.UpdateStatus(id, request.Status);
    if (payment is null)
    {
        return Results.NotFound();
    }

    await publisher.PublishAsync("payment.status.changed", payment);
    return Results.Ok(payment);
});

app.Run();

public sealed record CreatePaymentRequest(Guid OrderId, decimal Amount, string Currency, string Method);

public sealed record UpdatePaymentStatusRequest(string Status);

public sealed record Payment(Guid Id, string Reference, Guid OrderId, decimal Amount, string Currency, string Method, string Status, DateTimeOffset CreatedAt, string CreatedBy);

public sealed class PaymentStore
{
    private readonly ConcurrentDictionary<Guid, Payment> _payments = new();

    public PaymentStore()
    {
        var seeded = new[]
        {
            CreateSeed("PAY-9001", 349.97m, "Card", "Authorized"),
            CreateSeed("PAY-9002", 199.99m, "Transfer", "Settled"),
            CreateSeed("PAY-9003", 89.50m, "Wallet", "Failed")
        };

        foreach (var payment in seeded)
        {
            _payments[payment.Id] = payment;
        }
    }

    public IReadOnlyCollection<Payment> GetAll() => _payments.Values.OrderByDescending(payment => payment.CreatedAt).ToArray();

    public Payment? Get(Guid id) => _payments.TryGetValue(id, out var payment) ? payment : null;

    public Payment Create(CreatePaymentRequest request, string createdBy)
    {
        var payment = new Payment(
            Guid.NewGuid(),
            $"PAY-{Random.Shared.Next(10000, 99999)}",
            request.OrderId,
            request.Amount,
            string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency.Trim().ToUpperInvariant(),
            request.Method.Trim(),
            "Authorized",
            DateTimeOffset.UtcNow,
            createdBy);

        _payments[payment.Id] = payment;
        return payment;
    }

    public Payment? UpdateStatus(Guid id, string status)
    {
        if (!_payments.TryGetValue(id, out var existing))
        {
            return null;
        }

        var next = existing with { Status = status.Trim() };
        _payments[id] = next;
        return next;
    }

    private static Payment CreateSeed(string reference, decimal amount, string method, string status)
    {
        return new Payment(Guid.NewGuid(), reference, Guid.NewGuid(), amount, "USD", method, status, DateTimeOffset.UtcNow.AddDays(-Random.Shared.Next(1, 8)), "seed");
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
        var exchangeName = configuration["EventBus:ExchangeName"] ?? "payments.events";
        channel.ExchangeDeclare(exchangeName, configuration["EventBus:ExchangeType"] ?? "topic", durable: true);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));
        var properties = channel.CreateBasicProperties();
        properties.ContentType = "application/json";
        properties.DeliveryMode = 2;
        channel.BasicPublish(exchangeName, routingKey, properties, body);

        return Task.CompletedTask;
    }
}
