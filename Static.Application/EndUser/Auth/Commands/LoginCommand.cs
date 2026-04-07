using FluentValidation;
using Static.Identity.Models;
using Static.MediatR.Command;

namespace Static.Application.EndUser.Auth.Commands;

/// <summary>Authenticates a user with username and password via Keycloak.</summary>
public sealed record LoginCommand(string Username, string Password) : ICommand<TokenResponse>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Username).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);
    }
}
