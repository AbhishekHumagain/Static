using System.Net;
using Static.Identity.Models;
using Static.Identity.Services;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Auth.Commands;

internal sealed class RefreshTokenCommandHandler(IKeycloakService keycloakService)
    : ICommandHandler<RefreshTokenCommand, TokenResponse>
{
    public async Task<Result<TokenResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var token = await keycloakService.RefreshAsync(request.RefreshToken, cancellationToken);
            return Result<TokenResponse>.From(token);
        }
        // Keycloak answers 400 (invalid_grant) or 401 when the refresh token is expired,
        // revoked or malformed. Only that means the session is over.
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
        {
            return AuthErrors.InvalidRefreshToken;
        }
        // Anything else — Keycloak down, restarting, timing out — is not the user's fault.
        // Reporting it as an invalid token would sign every active user out during a blip.
        catch (HttpRequestException)
        {
            return AuthErrors.IdentityProviderUnavailable;
        }
    }
}
