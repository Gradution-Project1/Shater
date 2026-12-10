using System.ComponentModel.DataAnnotations;

namespace Module.User.Application.Authentication.Contracts;

public sealed record ResendPasswordResetRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; init; } = string.Empty;
}
