namespace Module.User.Application.Features.Authentication.Contracts;

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAt,
    DateTime RefreshTokenExpiresAt,
    string FirstName = "",
    string LastName = "");
