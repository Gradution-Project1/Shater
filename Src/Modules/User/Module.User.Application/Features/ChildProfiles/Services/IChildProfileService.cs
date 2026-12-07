using Module.User.Application.Common.Results;
using Module.User.Application.Features.ChildProfiles.Contracts;

namespace Module.User.Application.Features.ChildProfiles.Services;

public interface IChildProfileService
{
    Task<Result<IReadOnlyList<ChildProfileResponse>>> GetAllAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);

    Task<Result<ChildProfileResponse>> GetByIdAsync(
        Guid parentId,
        Guid childId,
        CancellationToken cancellationToken = default);

    Task<Result<ChildProfileResponse>> CreateAsync(
        Guid parentId,
        CreateChildProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ChildProfileResponse>> UpdateAsync(
        Guid parentId,
        Guid childId,
        UpdateChildProfileRequest request,
        CancellationToken cancellationToken = default);
}
