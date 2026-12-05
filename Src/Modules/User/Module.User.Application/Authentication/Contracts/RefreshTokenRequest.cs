using System.ComponentModel.DataAnnotations;

namespace Module.User.Application.Authentication.Contracts;

public sealed record RefreshTokenRequest
{
    [Required]
    [MaxLength(500)]
    public string RefreshToken { get; init; } = string.Empty;
}
