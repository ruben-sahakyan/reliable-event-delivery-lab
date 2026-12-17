namespace TransactionalOutboxLab.Api.DTOs.Subscriptions;

public class PurchaseSubscriptionResponse
{
    public Guid TransactionId { get; set; }

    public Guid SubscriptionId { get; set; }

    public Guid BuyerId { get; set; }

    public Guid SellerId { get; set; }

    public decimal Amount { get; set; }
}