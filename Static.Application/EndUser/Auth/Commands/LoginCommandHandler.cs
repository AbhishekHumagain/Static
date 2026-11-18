using System.Net;
using System.Text;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Static.Domain.Enums;
using Static.Identity.Models;
using Static.Identity.Services;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Auth.Commands;

internal sealed class LoginCommandHandler(
    IKeycloakService keycloakService,
    ISender sender,
    ILogger<LoginCommandHandler> logger)
    : ICommandHandler<LoginCommand, TokenResponse>
{
    public async Task<Result<TokenResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        TokenResponse token;
        try
        {
            token = await keycloakService.LoginAsync(request.Username, request.Password, cancellationToken);
        }
        // Keycloak answers 400 (invalid_grant) or 401 for a wrong username or password and
        // for a disabled account. Only that is the user's doing.
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
        {
            await RecordAsync(request.Username, LoginResultType.InvalidCredentials, null, cancellationToken);
            return AuthErrors.InvalidCredentials;
        }
        // Anything else — Keycloak down, restarting, timing out — is not. Reporting it as a
        // wrong password sends people off to reset one that works.
        catch (HttpRequestException)
        {
            return AuthErrors.IdentityProviderUnavailable;
        }

        // Mirror the authenticated user into the local store (self-healing sync,
        // independent of how the account was originally created).
        await sender.Send(new SyncUserCommand(token.AccessToken), cancellationToken);

        await RecordAsync(request.Username, LoginResultType.Success, SubjectOf(token.AccessToken), cancellationToken);

        return Result<TokenResponse>.From(token);
    }

    /// <summary>The audit trail is a record of sign-ins, never a reason for one to fail.</summary>
    private async Task RecordAsync(string username, LoginResultType outcome, Guid? userId, CancellationToken ct)
    {
        try
        {
            await sender.Send(new RecordLoginAttemptCommand(username, outcome, userId), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not record a sign-in attempt.");
        }
    }

    /// <summary>The user id (<c>sub</c>) in an access token, or null if it cannot be read.</summary>
    private static Guid? SubjectOf(string accessToken)
    {
        try
        {
            var parts = accessToken.Split('.');
            if (parts.Length < 2) return null;

            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

            using var json = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));

            return json.RootElement.TryGetProperty("sub", out var sub) && Guid.TryParse(sub.GetString(), out var id)
                ? id
                : null;
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            return null;
        }
    }
}
