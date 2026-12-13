using System.ComponentModel.DataAnnotations;

namespace Module.User.Application.Features.Authentication.Contracts;

public sealed record ResetPasswordRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string ResetSessionToken { get; init; } = string.Empty;

    [Required]
    [MinLength(8)]
    [MaxLength(128)]
    public string NewPassword { get; init; } = string.Empty;

    [Required]
    [MaxLength(128)]
    [Compare(nameof(NewPassword))]
    public string ConfirmPassword { get; init; } = string.Empty;
}
