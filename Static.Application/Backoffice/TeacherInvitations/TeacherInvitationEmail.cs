using System.Net;
using Static.Application.Common.Email;

namespace Static.Application.Backoffice.TeacherInvitations;

/// <summary>
/// Builds the teacher-invitation email.
/// <para>
/// Kept as a pure function of its inputs so the wording can be reviewed and tested
/// without a mail server. Every interpolated value is HTML-encoded — names come from
/// admin input and must not be able to inject markup into the message.
/// </para>
/// </summary>
internal static class TeacherInvitationEmail
{
    public static EmailMessage Build(
        string recipientEmail,
        string? firstName,
        string acceptUrl,
        DateTime expiresAt)
    {
        var greeting = string.IsNullOrWhiteSpace(firstName) ? "Hello" : $"Hello {firstName.Trim()}";
        var expires  = expiresAt.ToString("dddd d MMMM yyyy 'at' HH:mm 'UTC'");

        var text =
            $"""
             {greeting},

             You have been invited to join Orion as a teacher.

             Create your account here:
             {acceptUrl}

             This link works once and expires on {expires}.

             If you were not expecting this invitation, you can ignore this email —
             no account is created until the link is used.
             """;

        var html =
            $"""
             <!doctype html>
             <html lang="en">
             <body style="margin:0;padding:24px;background:#f1f5f9;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;color:#0f172a;">
               <table role="presentation" cellpadding="0" cellspacing="0" style="max-width:520px;margin:0 auto;background:#ffffff;border-radius:12px;padding:32px;">
                 <tr><td>
                   <h1 style="margin:0 0 16px;font-size:20px;">You've been invited to teach on Orion</h1>
                   <p style="margin:0 0 16px;font-size:15px;line-height:1.6;">{WebUtility.HtmlEncode(greeting)},</p>
                   <p style="margin:0 0 24px;font-size:15px;line-height:1.6;">
                     An administrator has invited you to create a teacher account.
                   </p>
                   <p style="margin:0 0 24px;">
                     <a href="{WebUtility.HtmlEncode(acceptUrl)}"
                        style="display:inline-block;background:#4f46e5;color:#ffffff;text-decoration:none;padding:12px 20px;border-radius:8px;font-size:15px;font-weight:600;">
                       Create your account
                     </a>
                   </p>
                   <p style="margin:0 0 8px;font-size:13px;line-height:1.6;color:#475569;">
                     This link works once and expires on {WebUtility.HtmlEncode(expires)}.
                   </p>
                   <p style="margin:0;font-size:13px;line-height:1.6;color:#475569;">
                     If you weren't expecting this, you can ignore this email — no account is
                     created until the link is used.
                   </p>
                 </td></tr>
               </table>
             </body>
             </html>
             """;

        return new EmailMessage(
            recipientEmail,
            "You've been invited to teach on Orion",
            html,
            text);
    }
}
