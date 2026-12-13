namespace Module.User.Application.Features.Authentication.Contracts;

public sealed record VerifyPasswordResetOtpResponse(
    string ResetSessionToken,
    DateTime ExpiresAt);
