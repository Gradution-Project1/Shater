using Module.User.Application.Common.Abstractions;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Application.Features.Approvals.Abstractions;
using Module.User.Application.Features.Approvals.Contracts;
using Module.User.Domain.Enums;
using Module.User.Domain.Models;

namespace Module.User.Application.Features.Approvals.Services;

public class ParentApprovalService : IParentApprovalService
{
    private const string ApprovedDecision = "approved";
    private const string RejectedDecision = "rejected";

    private readonly IParentApprovalRepository _repository;
    private readonly IUserRepository _userRepository;

    public ParentApprovalService(
        IParentApprovalRepository repository,
        IUserRepository userRepository)
    {
        _repository = repository;
        _userRepository = userRepository;
    }

    public async Task<Result<ApprovalContentResponse>> GetContentAsync(
        Guid parentId,
        CancellationToken cancellationToken = default)
    {
        var parentExists = await _userRepository.ExistsAsync(
            parentId,
            cancellationToken);

        if (!parentExists)
        {
            return Result<ApprovalContentResponse>.Failure(
                ApprovalErrors.ParentNotFound);
        }

        var content = await _repository.GetActiveContentAsync(cancellationToken);

        if (content is null)
        {
            return Result<ApprovalContentResponse>.Failure(
                ApprovalErrors.ContentNotFound);
        }

        var response = new ApprovalContentResponse(
            content.Id.ToString(),
            content.Title,
            content.Description,
            content.Sections
                .Select(section => new ApprovalSectionResponse(
                    section.Heading,
                    section.Text))
                .ToList(),
            content.Version);

        return Result<ApprovalContentResponse>.Success(response);
    }

    public async Task<Result<ApprovalSubmissionResponse>> SubmitAsync(
        Guid parentId,
        SubmitApprovalRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var parentExists = await _userRepository.ExistsAsync(
            parentId,
            cancellationToken);

        if (!parentExists)
        {
            return Result<ApprovalSubmissionResponse>.Failure(
                ApprovalErrors.ParentNotFound);
        }

        if (string.IsNullOrWhiteSpace(request.ContentId) ||
            !Guid.TryParse(request.ContentId, out var contentId))
        {
            return Result<ApprovalSubmissionResponse>.Failure(
                ApprovalErrors.InvalidContentId);
        }

        if (!TryParseDecision(request.Decision, out var decision))
        {
            return Result<ApprovalSubmissionResponse>.Failure(
                ApprovalErrors.InvalidDecision);
        }

        var content = await _repository.GetActiveContentAsync(
            contentId,
            cancellationToken);

        if (content is null)
        {
            return Result<ApprovalSubmissionResponse>.Failure(
                ApprovalErrors.ContentNotFound);
        }

        var approval = await _repository.GetByParentIdAsync(
            parentId,
            cancellationToken);

        if (approval is null)
        {
            approval = new ParentApproval
            {
                Id = Guid.NewGuid(),
                ParentId = parentId
            };

            ApplyDecision(approval, content, decision, ipAddress);

            _repository.Add(approval);
        }
        else
        {
            ApplyDecision(approval, content, decision, ipAddress);

            _repository.Update(approval);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        var message = decision == ApprovalDecision.approved
            ? "Parent approval submitted successfully"
            : "Parent rejection submitted successfully";

        return Result<ApprovalSubmissionResponse>.Success(
            new ApprovalSubmissionResponse(
                message,
                decision == ApprovalDecision.approved
                    ? ApprovedDecision
                    : RejectedDecision));
    }

    public async Task<bool> HasApprovedAsync(
        Guid parentId,
        CancellationToken cancellationToken = default)
    {
        var content = await _repository.GetActiveContentAsync(cancellationToken);

        if (content is null)
        {
            return false;
        }

        return await _repository.HasApprovedAsync(
            parentId,
            content.Id,
            cancellationToken);
    }

    private static void ApplyDecision(
        ParentApproval approval,
        ApprovalContent content,
        ApprovalDecision decision,
        string? ipAddress)
    {
        approval.ContentId = content.Id;
        approval.ContentVersion = content.Version;
        approval.Decision = decision;
        approval.DecidedAt = DateTime.UtcNow;
        approval.IpAddress = LimitLength(ipAddress, 45);
    }

    private static bool TryParseDecision(
        string? value,
        out ApprovalDecision decision)
    {
        switch (value)
        {
            case ApprovedDecision:
                decision = ApprovalDecision.approved;
                return true;

            case RejectedDecision:
                decision = ApprovalDecision.rejected;
                return true;

            default:
                decision = default;
                return false;
        }
    }

    private static string? LimitLength(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Length <= maxLength
            ? value
            : value[..maxLength];
    }
}
