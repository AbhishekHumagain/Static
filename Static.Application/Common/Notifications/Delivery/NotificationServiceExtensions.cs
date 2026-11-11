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
    public static IServiceCollection AddNotificationDispatch(this IServiceCollection services) =>
        services.AddScoped<INotificationDispatcher, NotificationDispatcher>();
}
