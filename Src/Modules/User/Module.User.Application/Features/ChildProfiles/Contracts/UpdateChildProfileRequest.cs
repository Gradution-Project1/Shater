using System.ComponentModel.DataAnnotations;

namespace Module.User.Application.Features.ChildProfiles.Contracts;

public sealed record UpdateChildProfileRequest
{
    [MaxLength(100)]
    public string? Nickname { get; init; }

    public DateOnly? Birthdate { get; init; }
}
