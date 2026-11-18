namespace Static.Domain.Enums;

public enum LoginResultType
{
    Success = 1,
    InvalidUserNameOrEmailAddress,
    InvalidPassword,
    UserIsNotActive,
    UserEmailIsNotConfirmed,
    UnknownExternalLogin,
    LockedOut,
    UserPhoneNumberIsNotConfirmed,

    /// <summary>
    /// The identity provider rejected the sign-in. It does not say whether the username
    /// or the password was wrong, so neither of the more specific values would be true.
    /// </summary>
    InvalidCredentials
}