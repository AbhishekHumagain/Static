namespace Static.Application.Common.Email;

/// <summary>One outbound email, independent of how it is delivered.</summary>
/// <param name="To">Recipient address.</param>
/// <param name="Subject">Subject line.</param>
/// <param name="HtmlBody">HTML body.</param>
/// <param name="TextBody">
/// Plain-text alternative. Always provide one — some clients show it instead of the
/// HTML, and an invitation whose link is invisible is worse than no email.
/// </param>
public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string TextBody);

/// <summary>
/// Outcome of a delivery attempt.
/// <para>
/// Delivery is deliberately not treated as success-or-throw: when no SMTP server is
/// configured the caller still needs to complete its work and tell the operator to
/// share the link another way. <see cref="Delivered"/> distinguishes the two.
/// </para>
/// </summary>
/// <param name="Delivered">True only when a mail server accepted the message.</param>
/// <param name="Detail">Why it was not delivered, for logs and admin feedback.</param>
public sealed record EmailDeliveryResult(bool Delivered, string? Detail = null)
{
    public static readonly EmailDeliveryResult Sent = new(true);

    public static EmailDeliveryResult NotSent(string detail) => new(false, detail);
}
