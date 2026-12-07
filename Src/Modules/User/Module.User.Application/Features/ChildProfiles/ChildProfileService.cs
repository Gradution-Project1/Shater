using Module.User.Application.Approvals.Services;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Domain.Models;

namespace Module.User.Application.Features.ChildProfiles;

public class ChildProfileService : IChildProfileService
{
    public const int MaxChildrenPerParent = 3;

    private readonly IChildProfileRepository _repository;
    private readonly IParentApprovalService _parentApprovalService;

    public ChildProfileService(
        IChildProfileRepository repository,
        IParentApprovalService parentApprovalService)
    {
        _repository = repository;
        _parentApprovalService = parentApprovalService;
    }

    public async Task<Result<ChildProfileResponse>> CreateAsync(
        Guid parentId,
        CreateChildProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var nickname = request.Nickname?.Trim();

        if (string.IsNullOrEmpty(nickname))
        {
            return Result<ChildProfileResponse>.Failure(
                ChildProfileErrors.InvalidNickname);
        }

        if (request.Birthdate is null)
        {
            return Result<ChildProfileResponse>.Failure(
                ChildProfileErrors.InvalidBirthdate);
        }

        var birthdate = request.Birthdate.Value;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (birthdate > today)
        {
            return Result<ChildProfileResponse>.Failure(
                ChildProfileErrors.InvalidBirthdate);
        }

        var parentExists = await _repository.ParentExistsAsync(
            parentId,
            cancellationToken);

        if (!parentExists)
        {
            return Result<ChildProfileResponse>.Failure(
                ChildProfileErrors.ParentNotFound);
        }

        var hasApproved = await _parentApprovalService.HasApprovedAsync(
            parentId,
            cancellationToken);

        if (!hasApproved)
        {
            return Result<ChildProfileResponse>.Failure(
                ChildProfileErrors.ApprovalRequired);
        }

        var childrenCount = await _repository.CountByParentAsync(
            parentId,
            cancellationToken);

        if (childrenCount >= MaxChildrenPerParent)
        {
            return Result<ChildProfileResponse>.Failure(
                ChildProfileErrors.LimitReached);
        }

        var childProfile = new ChildProfile
        {
            Id = Guid.NewGuid(),
            ParentId = parentId,
            Nickname = nickname,
            // Stored truncated to YYYY-MM-01 for COPPA-compliant age banding.
            DobYearMonth = new DateOnly(birthdate.Year, birthdate.Month, 1)
        };

        await _repository.AddAsync(childProfile, cancellationToken);

        return Result<ChildProfileResponse>.Success(
            new ChildProfileResponse(
                childProfile.Id,
                childProfile.Nickname,
                childProfile.DobYearMonth!.Value));
    }
}
