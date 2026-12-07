using Module.User.Application.Features.ChildProfiles.Contracts;

namespace Module.User.PublicAPI.Contracts;

public sealed record ChildProfileEnvelope(
    bool Success,
    ChildProfileResponse Data);

public sealed record ChildProfileListEnvelope(
    bool Success,
    IReadOnlyList<ChildProfileResponse> Data);
