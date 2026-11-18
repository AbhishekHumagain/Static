using FluentValidation;
using Static.MediatR.Query;

namespace Static.Application.EndUser.Auth.Queries;

/// <summary>
/// Returns the Keycloak authorization URL that redirects the user to Google login.
/// The caller should open this URL in a browser / web-view.
/// After Google authenticates the user, Keycloak redirects to <see cref="RedirectUri"/>
/// with <c>?code=…</c> appended — pass that code to <c>ExchangeCodeCommand</c>.
/// </summary>
/// <param name="RedirectUri">Where to return to. Must be one of this application's own origins.</param>
/// <param name="State">
/// A random value the client made up and kept. It comes back with the code, and the
/// client refuses a response whose state it did not issue — which is what stops a
/// sign-in started by someone else from being completed in this browser.
/// </param>
public sealed record GetGoogleAuthUrlQuery(string RedirectUri, string State) : IQuery<string>;

public sealed class GetGoogleAuthUrlQueryValidator : AbstractValidator<GetGoogleAuthUrlQuery>
{
    public GetGoogleAuthUrlQueryValidator()
    {
        RuleFor(x => x.RedirectUri)
            .NotEmpty()
            .WithMessage("redirect_uri is required.")
            .Must(RedirectUriRules.IsAllowed)
            .WithMessage(RedirectUriRules.NotAllowedMessage);

        RuleFor(x => x.State)
            .NotEmpty()
            .MinimumLength(16)
            .MaximumLength(200)
            .WithMessage("state is required: a random value of at least 16 characters.");
    }
}
