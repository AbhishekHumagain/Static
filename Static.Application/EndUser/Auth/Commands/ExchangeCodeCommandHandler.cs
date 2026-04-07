using Static.Identity.Models;
using Static.Identity.Services;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Auth.Commands;

internal sealed class ExchangeCodeCommandHandler(IKeycloakService keycloakService)
    : ICommandHandler<ExchangeCodeCommand, TokenResponse>
{
    public async Task<Result<TokenResponse>> Handle(ExchangeCodeCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var token = await keycloakService.ExchangeCodeAsync(
                request.Code, request.RedirectUri, cancellationToken);

            return Result<TokenResponse>.From(token);
        }
        catch (HttpRequestException)
        {
            // Keycloak rejected the code (expired, already used, redirect_uri mismatch, etc.)
            return AuthErrors.InvalidCredentials;
        }
    }
}
