namespace Products.Domain.Entities;

/// <summary>
/// Records security and product lifecycle events for operational traceability.
/// </summary>
public sealed class AuditLog
{
    public Guid Id { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string EntityName { get; set; } = string.Empty;

    public string? EntityId { get; set; }

    public string? Actor { get; set; }

    public string? Summary { get; set; }

    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; }
}
