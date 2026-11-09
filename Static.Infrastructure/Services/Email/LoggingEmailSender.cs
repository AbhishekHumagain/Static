using Microsoft.Extensions.Logging;
using Static.Application.Common.Email;

namespace Static.Infrastructure.Services.Email;

/// <summary>
/// Stands in for a mail server when none is configured: writes the message to the log
/// and reports that it was not delivered.
/// <para>
/// This keeps local development and a fresh deployment working without SMTP
/// credentials — the invitation link appears in the API log and is also handed back to
/// the admin who created it. Registered only when "Email:Host" is absent, so it can
/// never silently swallow mail in an environment that expects delivery.
/// </para>
/// </summary>
internal sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public bool IsConfigured => false;

    public Task<EmailDeliveryResult> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        logger.LogWarning(
            "Email is not configured — '{Subject}' for {Recipient} was not sent. Body:\n{Body}",
            message.Subject, message.To, message.TextBody);

        return Task.FromResult(
            EmailDeliveryResult.NotSent("Email delivery is not configured on this server."));
    }
}
