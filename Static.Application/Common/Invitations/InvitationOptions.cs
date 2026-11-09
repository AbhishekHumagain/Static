namespace Static.Application.Common.Invitations;

/// <summary>
/// Settings for teacher invitations, bound from the "Invitations" configuration section.
/// </summary>
public sealed class InvitationOptions
{
    public const string Section = "Invitations";

    /// <summary>
    /// Base URL of the front-end that hosts the acceptance page. Defaults to
    /// <c>App:EndUserAppUrl</c> at registration so a deployment that already sets that
    /// needs no extra configuration.
    /// </summary>
    public string AppBaseUrl { get; set; } = string.Empty;

    /// <summary>Front-end route that redeems a token. The token is appended as a path segment.</summary>
    public string AcceptPath { get; set; } = "/invite";

    /// <summary>
    /// How long an invitation stays redeemable. Short enough that a leaked link ages
    /// out, long enough to survive a weekend.
    /// </summary>
    public int ExpiryHours { get; set; } = 72;

    /// <summary>The link handed to an invitee for <paramref name="rawToken"/>.</summary>
    public string BuildAcceptUrl(string rawToken) =>
        $"{AppBaseUrl.TrimEnd('/')}{'/' + AcceptPath.Trim('/')}/{rawToken}";
}
