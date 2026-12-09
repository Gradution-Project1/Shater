using Module.User.Application.Common.Results;

namespace Module.User.Application.Common.Errors;

public static class AuthErrors
{
    public const string DuplicateEmailCode = "Auth.DuplicateEmail";
    public const string InvalidCredentialsCode = "Auth.InvalidCredentials";
    public const string InvalidRefreshTokenCode = "Auth.InvalidRefreshToken";
    public const string RegistrationFailedCode = "Auth.RegistrationFailed";
    public const string EmailNotVerifiedCode = "Auth.EmailNotVerified";
    public const string InvalidVerificationCodeCode = "Auth.InvalidVerificationCode";
    public const string ExpiredVerificationCodeCode = "Auth.ExpiredVerificationCode";
    public const string AlreadyVerifiedCode = "Auth.AlreadyVerified";

    public static readonly Error DuplicateEmail =
        new(DuplicateEmailCode, "Email is already registered.");

    public static readonly Error InvalidCredentials =
        new(InvalidCredentialsCode, "Invalid credentials or account is not active.");

    public static readonly Error EmailNotVerified =
        new(EmailNotVerifiedCode, "Email address has not been verified yet.");

    public static readonly Error InvalidRefreshToken =
        new(InvalidRefreshTokenCode, "Invalid refresh token or session.");

    public static readonly Error InvalidVerificationCode =
        new(InvalidVerificationCodeCode, "The verification code is invalid.");

    public static readonly Error ExpiredVerificationCode =
        new(ExpiredVerificationCodeCode, "The verification code has expired.");

    public static readonly Error AlreadyVerified =
        new(AlreadyVerifiedCode, "Email address is already verified.");

    public static Error RegistrationFailed(string description) =>
        new(RegistrationFailedCode, description);
}
