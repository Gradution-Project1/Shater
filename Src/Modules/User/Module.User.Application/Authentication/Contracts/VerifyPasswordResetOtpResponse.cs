namespace Module.User.Application.Authentication.Contracts;

public sealed record VerifyPasswordResetOtpResponse(
    string ResetSessionToken,
    DateTime ExpiresAt);
