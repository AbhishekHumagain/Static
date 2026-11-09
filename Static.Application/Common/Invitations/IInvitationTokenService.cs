namespace Static.Application.Common.Invitations;

/// <summary>
/// Issues and hashes invitation tokens.
/// <para>
/// Only the hash is persisted, so the database never holds a credential that could be
/// replayed to create a Teacher account. Redemption hashes the incoming token and looks
/// up that hash.
/// </para>
/// </summary>
public interface IInvitationTokenService
{
    /// <summary>
    /// Mints a new token. The raw value is returned once, for the link; store only the hash.
    /// </summary>
    (string Raw, string Hash) Create();

    /// <summary>Hashes a token supplied by an invitee, for lookup.</summary>
    string Hash(string rawToken);
}
