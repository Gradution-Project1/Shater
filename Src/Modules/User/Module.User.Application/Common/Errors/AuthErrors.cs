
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

    public const string EmailNotVerifiedCode = "Auth.EmailNotVerified";
    public const string InvalidVerificationCodeCode = "Auth.InvalidVerificationCode";
    public const string ExpiredVerificationCodeCode = "Auth.ExpiredVerificationCode";
    public const string AlreadyVerifiedCode = "Auth.AlreadyVerified";

    public static readonly Error DuplicateEmail =
        new(DuplicateEmailCode, "Email is already registered.");

    public static readonly Error InvalidCredentials =
        new(InvalidCredentialsCode, "Invalid email or password.");

    public static readonly Error InvalidRefreshToken =
        new(InvalidRefreshTokenCode, "Invalid refresh token or session.");

    public static readonly Error InvalidPasswordResetToken =
        new(InvalidPasswordResetTokenCode, "Invalid or expired password reset token.");

    public static readonly Error PasswordResetFailed =
        new(PasswordResetFailedCode, "Password reset failed.");
    public static readonly Error EmailNotVerified =
    new(EmailNotVerifiedCode, "Email address is not verified.");
    public static readonly Error InvalidVerificationCode =
        new(InvalidVerificationCodeCode, "The verification code is invalid.");

    public static readonly Error ExpiredVerificationCode =
        new(ExpiredVerificationCodeCode, "The verification code has expired.");

    public static readonly Error AlreadyVerified =
        new(AlreadyVerifiedCode, "Email address is already verified.");

    public static Error RegistrationFailed(string description) =>
        new(RegistrationFailedCode, description);
}