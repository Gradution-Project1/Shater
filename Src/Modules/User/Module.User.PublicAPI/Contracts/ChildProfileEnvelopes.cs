using Module.User.Application.Features.ChildProfiles;

namespace Module.User.PublicAPI.Contracts;

public sealed record ChildProfileEnvelope(
    bool Success,
    ChildProfileResponse Data);
