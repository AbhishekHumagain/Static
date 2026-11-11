namespace Static.Infrastructure.Services.Notifications;

/// <summary>
/// Kafka settings, bound from the "Kafka" configuration section.
/// <para>
/// Leave <see cref="BootstrapServers"/> empty to run without a broker: notifications are
/// then handed to an in-process queue instead. That keeps local development and any
/// deployment without Kafka fully working, at the cost of durability across a restart.
/// </para>
/// </summary>
public sealed class KafkaOptions
{
    public const string Section = "Kafka";

    /// <summary>Comma-separated broker list, e.g. <c>kafka:9092</c>. Empty disables Kafka.</summary>
    public string BootstrapServers { get; init; } = string.Empty;

    public string NotificationsTopic { get; init; } = "orion.notifications";

    /// <summary>
    /// Consumer group. All API instances share one group, so each notification is
    /// delivered by exactly one of them rather than once per instance.
    /// </summary>
    public string ConsumerGroup { get; init; } = "orion.notifications.dispatcher";

    /// <summary>Partitions used when the topic has to be created.</summary>
    public int TopicPartitions { get; init; } = 3;

    public short TopicReplicationFactor { get; init; } = 1;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(BootstrapServers);
}
