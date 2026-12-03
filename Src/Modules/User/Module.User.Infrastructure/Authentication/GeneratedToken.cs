namespace Module.User.Infrastructure.Authentication;

public sealed record GeneratedToken(
    string Value,
    DateTime ExpiresAt
);