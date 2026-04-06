using System.ComponentModel.DataAnnotations;

namespace Static.Keycloak.Models;

public sealed record RegisterUserRequest
{
    [Required] public string Username { get; init; } = string.Empty;
    [Required][EmailAddress] public string Email { get; init; } = string.Empty;
    [Required] public string FirstName { get; init; } = string.Empty;
    [Required] public string LastName { get; init; } = string.Empty;
    [Required][MinLength(6)] public string Password { get; init; } = string.Empty;
}
