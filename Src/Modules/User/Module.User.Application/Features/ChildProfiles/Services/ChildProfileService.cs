using Module.User.Application.Common.Abstractions;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Application.Features.Approvals.Services;
using Module.User.Application.Features.ChildProfiles.Abstractions;
using Module.User.Application.Features.ChildProfiles.Contracts;
using Module.User.Domain.Models;

namespace Module.User.Application.Features.ChildProfiles.Services;

public class ChildProfileService : IChildProfileService
{
    public const int MaxChildrenPerParent = 3;

    private readonly IChildProfileRepository _repository;
    private readonly IUserRepository _userRepository;
    private readonly IParentApprovalService _parentApprovalService;

    public ChildProfileService(
        IChildProfileRepository repository,
        IUserRepository userRepository,
        IParentApprovalService parentApprovalService)
    {
        _repository = repository;
        _userRepository = userRepository;
        _parentApprovalService = parentApprovalService;
    }

    public async Task<Result<IReadOnlyList<ChildProfileResponse>>> GetAllAsync(
        Guid parentId,
        CancellationToken cancellationToken = default)
    {
        var parentExists = await _userRepository.ExistsAsync(
            parentId,
            cancellationToken);

        if (!parentExists)
        {
            return Result<IReadOnlyList<ChildProfileResponse>>.Failure(
                ChildProfileErrors.ParentNotFound);
        }

        var children = await _repository.GetByParentIdAsync(
            parentId,
            cancellationToken);

        IReadOnlyList<ChildProfileResponse> response = children
            .Select(ToResponse)
            .ToList();

        return Result<IReadOnlyList<ChildProfileResponse>>.Success(response);
    }

    public async Task<Result<ChildProfileResponse>> GetByIdAsync(
        Guid parentId,
        Guid childId,
        CancellationToken cancellationToken = default)
    {
        var childProfile = await _repository.GetByIdAsync(
            childId,
            cancellationToken);

        if (childProfile is null || childProfile.ParentId != parentId)
        {
            return Result<ChildProfileResponse>.Failure(
                ChildProfileErrors.NotFound);
        }

        return Result<ChildProfileResponse>.Success(ToResponse(childProfile));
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

        var parentExists = await _userRepository.ExistsAsync(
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

        _repository.Add(childProfile);

        await _repository.SaveChangesAsync(cancellationToken);

        return Result<ChildProfileResponse>.Success(ToResponse(childProfile));
    }

    public async Task<Result<ChildProfileResponse>> UpdateAsync(
        Guid parentId,
        Guid childId,
        UpdateChildProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var childProfile = await _repository.GetByIdAsync(
            childId,
            cancellationToken);

        if (childProfile is null || childProfile.ParentId != parentId)
        {
            return Result<ChildProfileResponse>.Failure(
                ChildProfileErrors.NotFound);
        }

        var hasChanges = false;

        if (request.Nickname is not null)
        {
            var nickname = request.Nickname.Trim();

            if (string.IsNullOrEmpty(nickname))
            {
                return Result<ChildProfileResponse>.Failure(
                    ChildProfileErrors.InvalidNickname);
            }

            childProfile.Nickname = nickname;
            hasChanges = true;
        }

        if (request.Birthdate is not null)
        {
            var birthdate = request.Birthdate.Value;
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            if (birthdate > today)
            {
                return Result<ChildProfileResponse>.Failure(
                    ChildProfileErrors.InvalidBirthdate);
            }

            childProfile.DobYearMonth = new DateOnly(
                birthdate.Year,
                birthdate.Month,
                1);
            hasChanges = true;
        }

        if (!hasChanges)
        {
            return Result<ChildProfileResponse>.Failure(
                ChildProfileErrors.NoChanges);
        }

        _repository.Update(childProfile);

        await _repository.SaveChangesAsync(cancellationToken);

        return Result<ChildProfileResponse>.Success(ToResponse(childProfile));
    }

    private static ChildProfileResponse ToResponse(ChildProfile childProfile)
    {
        return new ChildProfileResponse(
            childProfile.Id,
            childProfile.Nickname,
            childProfile.DobYearMonth);
    }
}
