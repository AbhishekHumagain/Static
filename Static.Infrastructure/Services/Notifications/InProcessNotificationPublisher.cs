using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Static.Application.Common.Notifications.Delivery;

namespace Static.Infrastructure.Services.Notifications;

/// <summary>
/// Stands in for Kafka when no broker is configured, using an in-memory queue.
/// <para>
/// Registered only when <c>Kafka:BootstrapServers</c> is empty, so it can never silently
/// replace a broker a deployment expects. It keeps local development and any
/// Kafka-less environment fully working, and gives callers the same shape: publishing
/// returns immediately and delivery happens on a background worker, so a slow mail server
/// never holds up a request.
/// </para>
/// <para>
/// The difference that matters: this queue lives in memory, so anything still in it is
/// lost if the process stops. The notification rows already written survive; the ones not
/// yet dispatched do not. That is the trade for not running a broker.
/// </para>
/// </summary>
internal sealed class InProcessNotificationPublisher : INotificationPublisher
{
    // Bounded so a flood cannot exhaust memory; the oldest waiting item is dropped first,
    // which is the right loss for notifications — the newest are the ones users care about.
    private readonly Channel<NotificationMessage> _queue =
        Channel.CreateBounded<NotificationMessage>(new BoundedChannelOptions(1_000)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });

    public ChannelReader<NotificationMessage> Reader => _queue.Reader;

    public Task PublishAsync(NotificationMessage message, CancellationToken ct = default)
    {
        _queue.Writer.TryWrite(message);
        return Task.CompletedTask;
    }

    public Task PublishManyAsync(IEnumerable<NotificationMessage> messages, CancellationToken ct = default)
    {
        foreach (var message in messages)
            _queue.Writer.TryWrite(message);

        return Task.CompletedTask;
    }
}

/// <summary>Drains <see cref="InProcessNotificationPublisher"/> and dispatches each message.</summary>
internal sealed class InProcessNotificationWorker(
    InProcessNotificationPublisher publisher,
    IServiceScopeFactory scopeFactory,
    ILogger<InProcessNotificationWorker> logger) : Microsoft.Extensions.Hosting.BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Notification worker started with the in-process queue (no Kafka broker configured).");

        await foreach (var message in publisher.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                // A scope per message: the dispatcher uses scoped repositories and a unit
                // of work, which must not be shared across messages.
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider
                           .GetRequiredService<INotificationDispatcher>()
                           .DispatchAsync(message, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Swallowed on purpose: one bad message must not stop the worker and
                // silently kill notifications for everyone.
                logger.LogError(ex,
                    "Could not dispatch notification {MessageId}.", message.MessageId);
            }
        }
    }
}
