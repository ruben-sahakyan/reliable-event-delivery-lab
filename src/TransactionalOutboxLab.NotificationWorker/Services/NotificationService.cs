using TransactionalOutboxLab.NotificationWorker.Events;

namespace TransactionalOutboxLab.NotificationWorker.Services;

public class NotificationService
{
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        ILogger<NotificationService> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(
        SubscriptionPurchasedEvent message)
    {
        var data = message.Data;

        _logger.LogInformation(
            "Simulated email to {Email}: " +
            "Hello {BuyerFirstName} {BuyerLastName}, " +
            "you have successfully purchased a subscription " +
            "from {SellerName} for {Amount} USD. " +
            "EventId: {EventId}",
            data.BuyerEmail,
            data.BuyerFirstName,
            data.BuyerLastName,
            data.SellerFirstName,
            data.Amount,
            message.EventId);

        return Task.CompletedTask;
    }
}