namespace TransactionalOutboxLab.Api.Events;

public class SubscriptionPurchasedEventData
{
    public Guid TransactionId { get; set; }

    public Guid SubscriptionId { get; set; }

    public Guid BuyerId { get; set; }

    public string BuyerFirstName { get; set; } = string.Empty;

    public string BuyerLastName { get; set; } = string.Empty;

    public string BuyerEmail { get; set; } = string.Empty;

    public Guid SellerId { get; set; }

    public string SellerFirstName { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}