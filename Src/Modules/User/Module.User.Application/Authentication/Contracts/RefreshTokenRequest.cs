namespace Module.User.Application.Authentication.Contracts;

public sealed record RefreshTokenRequest(
    string RefreshToken
);