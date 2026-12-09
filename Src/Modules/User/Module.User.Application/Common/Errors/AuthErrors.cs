using Module.User.Application.Common.Results;

namespace Module.User.Application.Common.Errors;

public static class AuthErrors
{
    public const string DuplicateEmailCode = "Auth.DuplicateEmail";
    public const string InvalidCredentialsCode = "Auth.InvalidCredentials";
    public const string InvalidRefreshTokenCode = "Auth.InvalidRefreshToken";
    public const string RegistrationFailedCode = "Auth.RegistrationFailed";
    public const string InvalidPasswordResetTokenCode = "Auth.InvalidPasswordResetToken";
    public const string PasswordResetFailedCode = "Auth.PasswordResetFailed";

    public static readonly Error DuplicateEmail =
        new(DuplicateEmailCode, "Email is already registered.");

    public static readonly Error InvalidCredentials =
        new(InvalidCredentialsCode, "Invalid credentials or account is not active.");

    public static readonly Error InvalidRefreshToken =
        new(InvalidRefreshTokenCode, "Invalid refresh token or session.");

    public static readonly Error InvalidPasswordResetToken =
        new(InvalidPasswordResetTokenCode, "Invalid or expired password reset token.");

    public static readonly Error PasswordResetFailed =
        new(PasswordResetFailedCode, "Password reset failed.");

    public static Error RegistrationFailed(string description) =>
        new(RegistrationFailedCode, description);
}
