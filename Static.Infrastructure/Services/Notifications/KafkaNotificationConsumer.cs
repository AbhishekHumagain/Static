using System.Text.Json;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Static.Application.Common.Notifications.Delivery;

namespace Static.Infrastructure.Services.Notifications;

/// <summary>
/// Consumes the notifications topic and dispatches each message.
/// <para>
/// Offsets are committed manually, only after a message has been dispatched. With
/// auto-commit, a crash between the commit and the dispatch would lose the notification
/// outright; this way the worst case is a redelivery, which the dispatcher recognises by
/// message id and skips. At-least-once, made idempotent at the point it matters.
/// </para>
/// </summary>
internal sealed class KafkaNotificationConsumer(
    IOptions<KafkaOptions> options,
    IServiceScopeFactory scopeFactory,
    ILogger<KafkaNotificationConsumer> logger) : Microsoft.Extensions.Hosting.BackgroundService
{
    private readonly KafkaOptions _options = options.Value;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Consume() blocks, so it gets its own long-running thread rather than tying up a
        // thread-pool thread for the lifetime of the process.
        return Task.Factory.StartNew(
            () => ConsumeLoop(stoppingToken),
            stoppingToken,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
    }

    private async Task ConsumeLoop(CancellationToken stoppingToken)
    {
        await EnsureTopicAsync(stoppingToken);

        var config = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId          = _options.ConsumerGroup,

            // Earliest so a freshly deployed consumer group picks up notifications
            // produced while it was not yet running.
            AutoOffsetReset  = AutoOffsetReset.Earliest,

            // Committed by hand once the work is actually done — see the class remarks.
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config)
            .SetErrorHandler((_, e) =>
                logger.LogWarning("Kafka consumer error: {Reason} (fatal: {Fatal})", e.Reason, e.IsFatal))
            .Build();

        consumer.Subscribe(_options.NotificationsTopic);

        logger.LogInformation(
            "Notification consumer started on {Topic} via {Brokers} (group {Group}).",
            _options.NotificationsTopic, _options.BootstrapServers, _options.ConsumerGroup);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string>? result;
                try
                {
                    result = consumer.Consume(stoppingToken);
                }
                catch (ConsumeException ex)
                {
                    // Transport-level problem — log and keep going; the broker may return.
                    logger.LogWarning(ex, "Kafka consume failed: {Reason}", ex.Error.Reason);
                    continue;
                }

                if (result?.Message?.Value is null) continue;

                NotificationMessage? message;
                try
                {
                    message = JsonSerializer.Deserialize<NotificationMessage>(result.Message.Value);
                }
                catch (JsonException ex)
                {
                    // Unparseable payloads are committed and dropped. Leaving the offset
                    // uncommitted would make this message block the partition forever.
                    logger.LogError(ex,
                        "Skipping malformed notification at {Offset}.", result.TopicPartitionOffset);
                    consumer.Commit(result);
                    continue;
                }

                if (message is null)
                {
                    consumer.Commit(result);
                    continue;
                }

                try
                {
                    using var scope = scopeFactory.CreateScope();
                    await scope.ServiceProvider
                               .GetRequiredService<INotificationDispatcher>()
                               .DispatchAsync(message, stoppingToken);

                    consumer.Commit(result);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // Offset deliberately left uncommitted: the message will be redelivered,
                    // and the dispatcher's idempotency check makes that safe.
                    logger.LogError(ex,
                        "Could not dispatch notification {MessageId}; leaving offset uncommitted.",
                        message.MessageId);
                }
            }
        }
        finally
        {
            // Leaves the group cleanly so the broker reassigns partitions immediately
            // instead of waiting for the session to time out.
            consumer.Close();
        }
    }

    /// <summary>
    /// Creates the topic if it does not exist, rather than relying on broker
    /// auto-creation — which is disabled on some deployments and would otherwise fail
    /// silently with no consumer and no error.
    /// </summary>
    private async Task EnsureTopicAsync(CancellationToken ct)
    {
        try
        {
            using var admin = new AdminClientBuilder(
                new AdminClientConfig { BootstrapServers = _options.BootstrapServers }).Build();

            await admin.CreateTopicsAsync([
                new TopicSpecification
                {
                    Name              = _options.NotificationsTopic,
                    NumPartitions     = _options.TopicPartitions,
                    ReplicationFactor = _options.TopicReplicationFactor
                }
            ]);

            logger.LogInformation("Created Kafka topic {Topic}.", _options.NotificationsTopic);
        }
        catch (CreateTopicsException ex) when (
            ex.Results.All(r => r.Error.Code == ErrorCode.TopicAlreadyExists))
        {
            // Expected on every start after the first.
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "Could not verify Kafka topic {Topic}; continuing in case it already exists.",
                _options.NotificationsTopic);
        }

        _ = ct;
    }
}
