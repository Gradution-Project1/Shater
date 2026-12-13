namespace Module.User.Application.Features.Authentication.Contracts;

public sealed record RegisterResponse(
    string Message,
    string Email,
    bool RequiresEmailVerification);
