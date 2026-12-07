namespace Module.User.Application.Features.ChildProfiles;

public sealed record ChildProfileResponse(
    Guid Id,
    string Nickname,
    DateOnly Birthdate);
