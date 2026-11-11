using System.Net;
using Static.Application.Common.Email;
using Static.Domain.Entities;
using Static.Domain.Enums;

namespace Static.Application.Common.Notifications.Delivery;

/// <summary>
/// Renders a notification as an email.
/// <para>
/// One template for every type, driven by the notification's own title and message, so a
/// new notification type needs no new email template. Security notices get a visibly
/// different framing, because "your password changed" has to read as something to act on
/// rather than an update to skim.
/// </para>
/// </summary>
internal static class NotificationEmail
{
    public static EmailMessage Build(User user, UserNotification notification)
    {
        var isSecurityNotice = notification.Type.IsSecurityNotice();
        var greeting = FirstName(user.FullName) is { } name ? $"Hello {name}" : "Hello";
        var body     = notification.Message ?? string.Empty;

        var text =
            $"""
             {greeting},

             {notification.Title}

             {body}

             {(isSecurityNotice
                 ? "If you did not make this change, reset your password immediately and contact your administrator."
                 : "You are receiving this because email notifications are on for your Orion account. You can turn them off under Profile → Preferences.")}
             """;

        var accent = isSecurityNotice ? "#b45309" : "#4f46e5";

        var html =
            $"""
             <!doctype html>
             <html lang="en">
             <body style="margin:0;padding:24px;background:#f1f5f9;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;color:#0f172a;">
               <table role="presentation" cellpadding="0" cellspacing="0" style="max-width:520px;margin:0 auto;background:#ffffff;border-radius:12px;padding:32px;">
                 <tr><td>
                   <p style="margin:0 0 16px;font-size:15px;line-height:1.6;">{WebUtility.HtmlEncode(greeting)},</p>
                   <h1 style="margin:0 0 12px;font-size:18px;color:{accent};">{WebUtility.HtmlEncode(notification.Title)}</h1>
                   <p style="margin:0 0 24px;font-size:15px;line-height:1.6;">{WebUtility.HtmlEncode(body)}</p>
                   <p style="margin:0;font-size:13px;line-height:1.6;color:#475569;">
                     {(isSecurityNotice
                         ? "If you did not make this change, reset your password immediately and contact your administrator."
                         : "You are receiving this because email notifications are on for your Orion account. You can turn them off under Profile &rarr; Preferences.")}
                   </p>
                 </td></tr>
               </table>
             </body>
             </html>
             """;

        var subject = isSecurityNotice
            ? $"Security alert: {notification.Title}"
            : notification.Title;

        return new EmailMessage(user.EmailAddress, subject, html, text);
    }

    private static string? FirstName(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return null;
        var trimmed = fullName.Trim();
        var space   = trimmed.IndexOf(' ');
        return space < 0 ? trimmed : trimmed[..space];
    }
}
