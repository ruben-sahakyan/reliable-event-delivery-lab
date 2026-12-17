using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TransactionalOutboxLab.Api.Data;
using TransactionalOutboxLab.Api.Events;

namespace TransactionalOutboxLab.Api.Messaging;

public class MessageRelay : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<MessageRelay> _logger;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public MessageRelay(
        IServiceScopeFactory scopeFactory,
        IEventPublisher eventPublisher,
        ILogger<MessageRelay> logger)
    {
        _scopeFactory = scopeFactory;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation("Message Relay started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingMessagesAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Message Relay processing failed.");
            }

            await Task.Delay(
                TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task ProcessPendingMessagesAsync(
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var messages = await dbContext.OutboxMessages
            .Where(message => !message.Status)
            .OrderBy(message => message.CreatedAt)
            .Take(10)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            cancellationToken.ThrowIfCancellationRequested();

            message.AttemptCount++;
            message.UpdatedAt = DateTime.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);

            try
            {
                var subscriptionPurchasedEvent =
                    JsonSerializer.Deserialize<SubscriptionPurchasedEvent>(
                        message.Payload, JsonOptions)
                    ?? throw new InvalidOperationException(
                        "Invalid outbox event payload.");

                await _eventPublisher.PublishAsync(
                    subscriptionPurchasedEvent,
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Event publication failed. EventId: {EventId}, Attempt: {Attempt}",
                    message.Id,
                    message.AttemptCount);

                continue;
            }

            message.Status = true;
            message.UpdatedAt = DateTime.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Event publication confirmed. EventId: {EventId}, Attempt: {Attempt}",
                message.Id,
                message.AttemptCount);
        }
    }
}