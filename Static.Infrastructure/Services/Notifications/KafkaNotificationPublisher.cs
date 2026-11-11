using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Static.Application.Common.Notifications.Delivery;

namespace Static.Infrastructure.Services.Notifications;

/// <summary>
/// Publishes notifications to Kafka.
/// <para>
/// Messages are keyed by recipient, so everything for one user lands on one partition and
/// is consumed in the order it was produced. The producer is a singleton because it is
/// thread-safe and holds its own connection pool and batching — creating one per call
/// would be both slow and wasteful.
/// </para>
/// <para>
/// Produce failures are logged, not thrown. A notification is a side effect of some other
/// action, and nobody should be unable to change their password because a broker is
/// unreachable.
/// </para>
/// </summary>
internal sealed class KafkaNotificationPublisher : INotificationPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly KafkaOptions _options;
    private readonly ILogger<KafkaNotificationPublisher> _logger;

    public KafkaNotificationPublisher(
        IOptions<KafkaOptions> options,
        ILogger<KafkaNotificationPublisher> logger)
    {
        _options = options.Value;
        _logger  = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = _options.BootstrapServers,

            // Acks.All with idempotence: a notification should not be lost to a broker
            // failover, and a produce retry must not create a second copy.
            Acks                  = Acks.All,
            EnableIdempotence     = true,
            MessageSendMaxRetries = 3,

            // Bounded so an unreachable broker cannot grow the in-memory queue without
            // limit; Produce then fails fast and we log instead of stalling requests.
            MessageTimeoutMs = 10_000,
        };

        _producer = new ProducerBuilder<string, string>(config)
            .SetErrorHandler((_, e) =>
                _logger.LogWarning("Kafka producer error: {Reason} (fatal: {Fatal})", e.Reason, e.IsFatal))
            .Build();
    }

    public async Task PublishAsync(NotificationMessage message, CancellationToken ct = default)
    {
        try
        {
            await _producer.ProduceAsync(
                _options.NotificationsTopic,
                new Message<string, string>
                {
                    // Per-user key: preserves ordering per recipient without forcing a
                    // single partition for the whole topic.
                    Key   = message.UserId.ToString(),
                    Value = JsonSerializer.Serialize(message)
                },
                ct);
        }
        catch (ProduceException<string, string> ex)
        {
            _logger.LogError(ex,
                "Could not publish notification {MessageId} for user {UserId}: {Reason}",
                message.MessageId, message.UserId, ex.Error.Reason);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Could not publish notification {MessageId} for user {UserId}.",
                message.MessageId, message.UserId);
        }
    }

    public async Task PublishManyAsync(IEnumerable<NotificationMessage> messages, CancellationToken ct = default)
    {
        foreach (var message in messages)
            await PublishAsync(message, ct);
    }

    public void Dispose()
    {
        // Gives queued messages a moment to reach the broker before shutdown.
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
