using Microsoft.Extensions.DependencyInjection;

namespace Static.Application.Common.Notifications.Delivery;

/// <summary>
/// Registers the part of notification delivery that lives in this assembly.
/// <para>
/// The dispatcher is internal, so it cannot be registered from the infrastructure layer.
/// The transports (Kafka or the in-process queue) and the realtime notifier are
/// registered where they are implemented.
/// </para>
/// </summary>
public static class NotificationServiceExtensions
{
    /// <summary>
    /// DI key under which the infrastructure layer registers the publisher that actually
    /// sends. Handlers never see it: they get the deferring publisher registered below.
    /// </summary>
    public const string TransportKey = DeferredNotificationPublisher.TransportKey;

    public static IServiceCollection AddNotificationDispatch(this IServiceCollection services) =>
        services
            .AddScoped<INotificationDispatcher, NotificationDispatcher>()
            // Scoped: it holds one request's notifications until that request has saved.
            .AddScoped<INotificationPublisher, DeferredNotificationPublisher>();
}
