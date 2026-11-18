using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Static.Results;

namespace Static.Application.Common.Notifications.Delivery;

/// <summary>
/// The publisher handlers see. Inside a request it holds notifications back until the
/// request's work is known to have been saved.
/// <para>
/// A handler raises its notifications before the unit of work commits. Sent straight
/// away, a commit that then failed would leave every student told about a document that
/// was never published — and even when it succeeded, the consumer could act on the
/// message before the row it describes existed. Holding them until after the commit
/// removes both: nothing is announced that did not happen.
/// </para>
/// <para>
/// This is not an outbox. If the process dies between the commit and the send, those
/// notifications are lost; what it guarantees is that none are sent for work that was
/// rolled back.
/// </para>
/// </summary>
internal sealed class DeferredNotificationPublisher(
    [FromKeyedServices(DeferredNotificationPublisher.TransportKey)] INotificationPublisher transport)
    : INotificationPublisher
{
    /// <summary>DI key of the publisher that actually sends (Kafka, or the in-process queue).</summary>
    public const string TransportKey = "notification-transport";

    private readonly List<NotificationMessage> _held = [];
    private int _depth;

    public Task PublishAsync(NotificationMessage message, CancellationToken ct = default)
    {
        // Outside a request there is no commit to wait for.
        if (_depth == 0) return transport.PublishAsync(message, ct);

        _held.Add(message);
        return Task.CompletedTask;
    }

    public Task PublishManyAsync(IEnumerable<NotificationMessage> messages, CancellationToken ct = default)
    {
        if (_depth == 0) return transport.PublishManyAsync(messages, ct);

        _held.AddRange(messages);
        return Task.CompletedTask;
    }

    /// <summary>Starts holding. Requests can nest (a handler sending another request).</summary>
    public void Begin() => _depth++;

    /// <summary>
    /// Ends one level of holding. When the outermost request finishes, what was held is
    /// sent if its work was saved and dropped if it was not.
    /// </summary>
    public async Task EndAsync(bool saved, CancellationToken ct)
    {
        if (--_depth > 0) return;

        if (_held.Count == 0) return;

        var messages = _held.ToList();
        _held.Clear();

        if (saved) await transport.PublishManyAsync(messages, ct);
    }
}

/// <summary>
/// Wraps the unit of work, so that by the time <see cref="DeferredNotificationPublisher.EndAsync"/>
/// runs the transaction has either committed or been abandoned.
/// </summary>
internal sealed class DeferredNotificationBehaviour<TRequest, TResponse>(INotificationPublisher publisher)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : IResult
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (publisher is not DeferredNotificationPublisher deferred)
            return await next();

        deferred.Begin();

        var saved = false;
        try
        {
            var response = await next();

            // The unit of work commits on success, and on a failure that asks for it.
            saved = response.IsSuccess || response.Error.CommitTransaction;
            return response;
        }
        finally
        {
            // CancellationToken.None: the work is saved; a client that has gone away is
            // no reason to drop the announcements that follow from it.
            await deferred.EndAsync(saved, CancellationToken.None);
        }
    }
}
