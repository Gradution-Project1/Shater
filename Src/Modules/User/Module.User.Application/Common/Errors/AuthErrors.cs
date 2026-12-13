
using Module.User.Application.Common.Results;

namespace Module.User.Application.Common.Errors;
public static class AuthErrors
{
    public const string DuplicateEmailCode = "Auth.DuplicateEmail";
    public const string InvalidCredentialsCode = "Auth.InvalidCredentials";
    public const string InvalidRefreshTokenCode = "Auth.InvalidRefreshToken";
    public const string RegistrationFailedCode = "Auth.RegistrationFailed";

    public const string InvalidPasswordResetOtpCode = "Auth.InvalidPasswordResetOtp";
    public const string ExpiredPasswordResetOtpCode = "Auth.ExpiredPasswordResetOtp";
    public const string TooManyPasswordResetAttemptsCode = "Auth.TooManyPasswordResetAttempts";
    public const string PasswordResetCooldownCode = "Auth.PasswordResetCooldown";
    public const string InvalidPasswordResetSessionCode = "Auth.InvalidPasswordResetSession";
    public const string PasswordResetEmailFailedCode = "Auth.PasswordResetEmailFailed";
    public const string PasswordResetFailedCode = "Auth.PasswordResetFailed";

    public const string EmailNotVerifiedCode = "Auth.EmailNotVerified";
    public const string InvalidVerificationCodeCode = "Auth.InvalidVerificationCode";
    public const string ExpiredVerificationCodeCode = "Auth.ExpiredVerificationCode";
    public const string AlreadyVerifiedCode = "Auth.AlreadyVerified";
    public const string VerificationEmailFailedCode = "Auth.VerificationEmailFailed";

    public static readonly Error DuplicateEmail =
        new(DuplicateEmailCode, "Email is already registered.");

    public static readonly Error InvalidCredentials =
        new(InvalidCredentialsCode, "Invalid email or password.");

    public static readonly Error InvalidRefreshToken =
        new(InvalidRefreshTokenCode, "Invalid refresh token or session.");

    public static readonly Error InvalidPasswordResetOtp =
        new(InvalidPasswordResetOtpCode, "The password reset code is invalid.");

    public static readonly Error ExpiredPasswordResetOtp =
        new(ExpiredPasswordResetOtpCode, "The password reset code has expired. Please request a new one.");

    public static readonly Error TooManyPasswordResetAttempts =
        new(TooManyPasswordResetAttemptsCode, "Too many invalid attempts. Please request a new password reset code.");

    public static readonly Error PasswordResetCooldown =
        new(PasswordResetCooldownCode, "Please wait before requesting another password reset code.");

    public static readonly Error InvalidPasswordResetSession =
        new(InvalidPasswordResetSessionCode, "Invalid or expired password reset session. Please verify a new code.");

    public static readonly Error PasswordResetEmailFailed =
        new(PasswordResetEmailFailedCode, "The password reset email could not be sent. Please try again later.");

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

    public static readonly Error VerificationEmailFailed =
        new(VerificationEmailFailedCode, "The verification email could not be sent. Please try again later.");

    public static Error RegistrationFailed(string description) =>
        new(RegistrationFailedCode, description);
}