using Module.User.Application.Common.Results;

namespace Module.User.Application.Features.ChildProfiles;

public interface IChildProfileService
{
    Task<Result<ChildProfileResponse>> CreateAsync(
        Guid parentId,
        CreateChildProfileRequest request,
        CancellationToken cancellationToken = default);
}
