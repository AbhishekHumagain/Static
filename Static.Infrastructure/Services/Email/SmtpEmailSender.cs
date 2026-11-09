using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Static.Application.Common.Email;

namespace Static.Infrastructure.Services.Email;

/// <summary>
/// Delivers email over SMTP.
/// <para>
/// Uses the framework's own SMTP client rather than pulling in a mail library, since
/// the requirement is a handful of plain transactional messages. Delivery failures are
/// logged and returned, never thrown: an invitation row must still be written when the
/// mail server is unreachable, so the admin can fall back to the copyable link.
/// </para>
/// </summary>
internal sealed class SmtpEmailSender(
    IOptions<EmailOptions> options,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly EmailOptions _opt = options.Value;

    public bool IsConfigured => _opt.IsConfigured;

    public async Task<EmailDeliveryResult> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        if (!_opt.IsConfigured)
            return EmailDeliveryResult.NotSent("No SMTP host is configured.");

        try
        {
            using var client = new SmtpClient(_opt.Host, _opt.Port)
            {
                EnableSsl = _opt.UseSsl,
                Timeout   = _opt.TimeoutSeconds * 1000,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            if (!string.IsNullOrWhiteSpace(_opt.Username))
            {
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(_opt.Username, _opt.Password);
            }

            using var mail = new MailMessage
            {
                From = new MailAddress(_opt.ResolvedFromAddress, _opt.FromName),
                Subject = message.Subject,
                Body = message.TextBody,
                IsBodyHtml = false
            };
            mail.To.Add(message.To);

            // Both parts are attached so clients that prefer plain text still show the link.
            mail.AlternateViews.Add(
                AlternateView.CreateAlternateViewFromString(message.TextBody, null, "text/plain"));
            mail.AlternateViews.Add(
                AlternateView.CreateAlternateViewFromString(message.HtmlBody, null, "text/html"));

            await client.SendMailAsync(mail, ct);

            logger.LogInformation("Sent '{Subject}' to {Recipient}", message.Subject, message.To);
            return EmailDeliveryResult.Sent;
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException or IOException)
        {
            logger.LogError(ex, "Could not send '{Subject}' to {Recipient}", message.Subject, message.To);
            return EmailDeliveryResult.NotSent($"The mail server rejected the message: {ex.Message}");
        }
    }
}
