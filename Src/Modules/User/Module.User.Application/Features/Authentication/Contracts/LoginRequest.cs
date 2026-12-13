using System.ComponentModel.DataAnnotations;

namespace Module.User.Application.Features.Authentication.Contracts;

public sealed record LoginRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string Password { get; init; } = string.Empty;
}
