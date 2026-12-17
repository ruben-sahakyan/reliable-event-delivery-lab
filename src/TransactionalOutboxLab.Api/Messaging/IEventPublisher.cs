using TransactionalOutboxLab.Api.Events;

namespace TransactionalOutboxLab.Api.Messaging;

public interface IEventPublisher
{
    Task PublishAsync(
        SubscriptionPurchasedEvent message,
        CancellationToken cancellationToken = default);
}