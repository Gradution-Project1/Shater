using System.ComponentModel.DataAnnotations;

namespace Module.User.Application.Features.Authentication.Contracts;

public sealed record RegisterRequest
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MinLength(8)]
    [MaxLength(128)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [MaxLength(128)]
    [Compare(nameof(Password))]
    public string ConfirmPassword { get; init; } = string.Empty;
}
