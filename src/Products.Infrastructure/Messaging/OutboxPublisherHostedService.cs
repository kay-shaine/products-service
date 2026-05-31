using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Products.Domain.Repositories;

namespace Products.Infrastructure.Messaging;

public sealed class OutboxPublisherHostedService : BackgroundService
{
    private readonly ILogger<OutboxPublisherHostedService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public OutboxPublisherHostedService(IServiceScopeFactory scopeFactory, ILogger<OutboxPublisherHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await PublishPendingMessagesAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }

    private async Task PublishPendingMessagesAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var outboxRepository = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        var eventBus = scope.ServiceProvider.GetRequiredService<IEventBus>();

        var messages = await outboxRepository.GetPendingAsync(20, cancellationToken);
        foreach (var message in messages)
        {
            try
            {
                await eventBus.PublishAsync(message, cancellationToken);
                await outboxRepository.MarkPublishedAsync(message, cancellationToken);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to publish integration event {OutboxMessageId}", message.Id);
                await outboxRepository.MarkFailedAsync(message, exception.Message, cancellationToken);
            }
        }
    }
}
