namespace Module.User.Application.Features.ChildProfiles.Contracts;

public sealed record ChildProfileResponse(
    Guid Id,
    string Nickname,
    DateOnly? Birthdate);
