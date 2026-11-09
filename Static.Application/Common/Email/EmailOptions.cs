namespace Static.Application.Common.Email;

/// <summary>
/// SMTP settings, bound from the "Email" configuration section.
/// <para>
/// Leave <see cref="Host"/> empty to run without email: the application then logs
/// each message instead of sending it, and the teacher-invitation flow hands the
/// admin a copyable link. Nothing fails for want of a mail server.
/// </para>
/// </summary>
public sealed class EmailOptions
{
    public const string Section = "Email";

    /// <summary>SMTP host. Empty disables delivery.</summary>
    public string Host { get; init; } = string.Empty;

    public int Port { get; init; } = 587;

    /// <summary>STARTTLS / implicit TLS. Keep on for anything but a local relay.</summary>
    public bool UseSsl { get; init; } = true;

    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    /// <summary>Envelope sender. Falls back to <see cref="Username"/> when empty.</summary>
    public string FromAddress { get; init; } = string.Empty;

    public string FromName { get; init; } = "Orion";

    /// <summary>Seconds before a send attempt is abandoned.</summary>
    public int TimeoutSeconds { get; init; } = 20;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);

    public string ResolvedFromAddress =>
        !string.IsNullOrWhiteSpace(FromAddress) ? FromAddress : Username;
}
