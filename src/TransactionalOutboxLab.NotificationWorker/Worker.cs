using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using TransactionalOutboxLab.NotificationWorker.Messaging;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using TransactionalOutboxLab.NotificationWorker.Events;
using TransactionalOutboxLab.NotificationWorker.Services;

namespace TransactionalOutboxLab.NotificationWorker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;

    private readonly RabbitMqOptions _options;

    private const string ExchangeName = "subscription.events";

    private const string QueueName = "notifications.subscription.purchased";

    private const string RoutingKey = "subscription.purchased";

    private readonly NotificationService _notificationService;

    private static readonly JsonSerializerOptions JsonOptions =
    new(JsonSerializerDefaults.Web);

    public Worker(
        ILogger<Worker> logger,
        IOptions<RabbitMqOptions> options,
        NotificationService notificationService)
    {
        _logger = logger;
        _options = options.Value;
        _notificationService = notificationService;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,

            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
        };

        await using var connection =
            await factory.CreateConnectionAsync(stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        await DeclareTopologyAsync(channel, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var body = eventArgs.Body.ToArray();

                var json = Encoding.UTF8.GetString(body);

                var message = JsonSerializer.Deserialize<SubscriptionPurchasedEvent>(
                    json,
                    JsonOptions);

                if (message is null)
                {
                    throw new InvalidOperationException(
                        "Message deserialization returned null.");
                }

                if (message.EventType != "SubscriptionPurchased" ||
                    message.EventVersion != 1)
                {
                    throw new InvalidOperationException(
                        "Unsupported event type or version.");
                }

                if (message.EventId == Guid.Empty ||
                    message.Data is null ||
                    string.IsNullOrWhiteSpace(message.Data.BuyerEmail))
                {
                    throw new InvalidOperationException(
                        "Invalid event payload.");
                }

                _logger.LogInformation(
                    "Received event {EventId}, type {EventType}, version {EventVersion}",
                    message.EventId,
                    message.EventType,
                    message.EventVersion);

                await _notificationService.SendAsync(message);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to process message.");

                await channel.BasicNackAsync(
                    deliveryTag: eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: false);

                return;
            }

            await channel.BasicAckAsync(
                deliveryTag: eventArgs.DeliveryTag,
                multiple: false);

            _logger.LogInformation(
                "Message acknowledged. DeliveryTag: {DeliveryTag}",
                eventArgs.DeliveryTag);
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "Notification Worker connected to RabbitMQ.");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task DeclareTopologyAsync(
        IChannel channel,
        CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(
            exchange: ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: QueueName,
            exchange: ExchangeName,
            routingKey: RoutingKey,
            cancellationToken: cancellationToken);
    }
}