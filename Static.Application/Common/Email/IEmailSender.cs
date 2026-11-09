namespace Static.Application.Common.Email;

/// <summary>
/// Sends transactional email. Implementations must not throw for ordinary delivery
/// failures — they report them through <see cref="EmailDeliveryResult"/> so callers
/// can finish their work and surface a fallback to the operator.
/// </summary>
public interface IEmailSender
{
    /// <summary>Whether a mail server is configured at all.</summary>
    bool IsConfigured { get; }

    Task<EmailDeliveryResult> SendAsync(EmailMessage message, CancellationToken ct = default);
}
