namespace Module.User.Infrastructure.Authentication.Models;

public sealed record GeneratedToken(
    string Value,
    DateTime ExpiresAt);
