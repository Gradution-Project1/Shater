namespace Module.User.Application.Authentication.Contracts;

public sealed record RegisterResponse(
    string Message,
    string Email,
    bool RequiresEmailVerification);
