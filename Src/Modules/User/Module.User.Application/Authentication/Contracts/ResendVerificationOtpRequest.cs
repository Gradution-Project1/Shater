using System.ComponentModel.DataAnnotations;

namespace Module.User.Application.Authentication.Contracts;

public sealed record ResendVerificationOtpRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; init; } = string.Empty;
}
