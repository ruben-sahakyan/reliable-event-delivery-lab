namespace TransactionalOutboxLab.NotificationWorker.Events;

public class SubscriptionPurchasedEvent
{
    public Guid EventId { get; set; }

    public string EventType { get; set; } = string.Empty;

    public int EventVersion { get; set; }

    public DateTime OccurredAt { get; set; }

    public SubscriptionPurchasedEventData Data { get; set; } = new();
}