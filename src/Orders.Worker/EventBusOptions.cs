namespace Orders.Worker;

public sealed class EventBusOptions
{
    public string HostName { get; init; } = "localhost";

    public int Port { get; init; } = 5672;

    public string VirtualHost { get; init; } = "/";

    public string Username { get; init; } = "products";

    public string Password { get; init; } = "products-dev-password";

    public string ExchangeName { get; init; } = "products.events";

    public string QueueName { get; init; } = "orders.products.events";

    public string[] RoutingKeys { get; init; } =
    [
        "products.product-created.v1",
        "products.product-updated.v1",
        "products.product-deleted.v1"
    ];
}
