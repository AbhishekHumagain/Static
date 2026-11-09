using System.Security.Cryptography;
using System.Text;
using Static.Application.Common.Invitations;

namespace Static.Infrastructure.Services;

/// <summary>
/// Cryptographically random invitation tokens, stored as SHA-256 hashes.
/// <para>
/// 32 bytes from the OS CSPRNG, base64url-encoded so the token is URL-safe without
/// escaping. SHA-256 is the right primitive here rather than a password hash: the token
/// is high-entropy and machine-generated, so it is not brute-forceable and does not need
/// a slow KDF — and lookups must stay a single indexed query.
/// </para>
/// </summary>
internal sealed class InvitationTokenService : IInvitationTokenService
{
    private const int TokenBytes = 32;

    public (string Raw, string Hash) Create()
    {
        var raw = Base64UrlEncode(RandomNumberGenerator.GetBytes(TokenBytes));
        return (raw, Hash(raw));
    }

    public string Hash(string rawToken) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes)
               .Replace('+', '-')
               .Replace('/', '_')
               .TrimEnd('=');
}
