using System.ComponentModel.DataAnnotations;

namespace Module.User.Application.Features.ChildProfiles;

public sealed record CreateChildProfileRequest
{
    [Required]
    [MaxLength(100)]
    public string Nickname { get; init; } = string.Empty;

    [Required]
    public DateOnly? Birthdate { get; init; }
}
