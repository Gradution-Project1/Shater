using Module.User.Application.Common.Results;

namespace Module.User.Application.Common.Errors;

public static class AuthErrors
{
    public const string DuplicateEmailCode = "Auth.DuplicateEmail";
    public const string InvalidCredentialsCode = "Auth.InvalidCredentials";
    public const string InvalidRefreshTokenCode = "Auth.InvalidRefreshToken";
    public const string RegistrationFailedCode = "Auth.RegistrationFailed";

    public static readonly Error DuplicateEmail =
        new(DuplicateEmailCode, "Email is already registered.");

    public static readonly Error InvalidCredentials =
        new(InvalidCredentialsCode, "Invalid credentials or account is not active.");

    public static readonly Error InvalidRefreshToken =
        new(InvalidRefreshTokenCode, "Invalid refresh token or session.");

    public static Error RegistrationFailed(string description) =>
        new(RegistrationFailedCode, description);
}
