using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using TransactionalOutboxLab.Api.Events;
using System.Text;
using System.Text.Json;

namespace TransactionalOutboxLab.Api.Messaging;

public class RabbitMqPublisher : IEventPublisher, IAsyncDisposable
{
    private readonly RabbitMqOptions _options;

    private IConnection? _connection;

    private IChannel? _channel;

    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private const string ExchangeName = "subscription.events";

    private const string QueueName = "notifications.subscription.purchased";

    private const string RoutingKey = "subscription.purchased";

    private static readonly JsonSerializerOptions JsonOptions =
    new(JsonSerializerDefaults.Web);

    public RabbitMqPublisher(IOptions<RabbitMqOptions> options)
    {
        _options = options.Value;
    }

    public async ValueTask DisposeAsync()
    {
        await _semaphore.WaitAsync();

        try
        {
            if (_channel is not null)
            {
                await _channel.DisposeAsync();
                _channel = null;
            }
        }
        finally
        {
            try
            {
                if (_connection is not null)
                {
                    await _connection.DisposeAsync();
                    _connection = null;
                }
            }
            finally
            {
                _semaphore.Release();
                _semaphore.Dispose();
            }
        }
    }

    public async Task PublishAsync(
        SubscriptionPurchasedEvent message,
        CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            await EnsureConnectionAsync(cancellationToken);

            var json = JsonSerializer.Serialize(message, JsonOptions);

            var body = Encoding.UTF8.GetBytes(json);

            var properties = new BasicProperties
            {
                ContentType = "application/json",
                MessageId = message.EventId.ToString(),
                Persistent = true
            };

            await _channel!.BasicPublishAsync(
                exchange: ExchangeName,
                routingKey: RoutingKey,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);
        }
        finally
        {
            _semaphore.Release();
        }
    }


    private async Task EnsureConnectionAsync(
        CancellationToken cancellationToken)
    {
        if (_connection is { IsOpen: true } &&
            _channel is { IsOpen: true })
        {
            return;
        }

        if (_channel is not null)
        {
            await _channel.DisposeAsync();
            _channel = null;
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }

        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,

            AutomaticRecoveryEnabled = false
        };

        _connection = await factory.CreateConnectionAsync(
            cancellationToken);

        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        var channel = await _connection.CreateChannelAsync(
            options: channelOptions,
            cancellationToken: cancellationToken);

        try
        {
            await DeclareTopologyAsync(channel, cancellationToken);

            _channel = channel;
        }
        catch
        {
            await channel.DisposeAsync();
            throw;
        }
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