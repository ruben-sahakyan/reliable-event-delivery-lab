namespace TransactionalOutboxLab.Api.Events;

public class SubscriptionPurchasedEvent
{
    public Guid EventId { get; set; }

    public string EventType { get; set; } = "SubscriptionPurchased";

    public int EventVersion { get; set; } = 1;

    public DateTime OccurredAt { get; set; }

    public SubscriptionPurchasedEventData Data { get; set; } = new();
}