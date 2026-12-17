namespace TransactionalOutboxLab.NotificationWorker.Events;

public class SubscriptionPurchasedEventData
{
    public string BuyerFirstName { get; set; } = string.Empty;

    public string BuyerLastName { get; set; } = string.Empty;

    public string BuyerEmail { get; set; } = string.Empty;

    public Guid SellerId { get; set; }

    public string SellerFirstName { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}