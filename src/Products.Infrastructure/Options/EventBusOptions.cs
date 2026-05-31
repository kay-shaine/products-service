namespace Products.Infrastructure.Options;

public sealed class EventBusOptions
{
    public const string SectionName = "EventBus";

    public string Provider { get; init; } = "Logging";

    public string HostName { get; init; } = "localhost";

    public int Port { get; init; } = 5672;

    public string VirtualHost { get; init; } = "/";

    public string Username { get; init; } = "guest";

    public string Password { get; init; } = "guest";

    public string ExchangeName { get; init; } = "products.events";

    public string ExchangeType { get; init; } = "topic";
}
