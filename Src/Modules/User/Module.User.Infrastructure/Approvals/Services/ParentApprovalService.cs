using Microsoft.EntityFrameworkCore;
using Module.User.Application.Approvals.Contracts;
using Module.User.Application.Approvals.Services;
using Module.User.Application.Common.Errors;
using Module.User.Application.Common.Results;
using Module.User.Domain.Enums;
using Module.User.Domain.Models;
using Module.User.Infrastructure.Persistence;

namespace Module.User.Infrastructure.Approvals.Services;

public class ParentApprovalService : IParentApprovalService
{
    private const string ApprovedDecision = "approved";
    private const string RejectedDecision = "rejected";

    private readonly UserDbContext _dbContext;

    public ParentApprovalService(UserDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<ApprovalContentResponse>> GetContentAsync(
        Guid parentId,
        CancellationToken cancellationToken = default)
    {
        var parentExists = await _dbContext.Users
            .AnyAsync(x => x.Id == parentId, cancellationToken);

        if (!parentExists)
        {
            return Result<ApprovalContentResponse>.Failure(
                ApprovalErrors.ParentNotFound);
        }

        var content = await _dbContext.ApprovalContents
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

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
        var parentExists = await _dbContext.Users
            .AnyAsync(x => x.Id == parentId, cancellationToken);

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

        var content = await _dbContext.ApprovalContents
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == contentId && x.IsActive,
                cancellationToken);

        if (content is null)
        {
            return Result<ApprovalSubmissionResponse>.Failure(
                ApprovalErrors.ContentNotFound);
        }

        var approval = await _dbContext.ParentApprovals
            .SingleOrDefaultAsync(x => x.ParentId == parentId, cancellationToken);

        if (approval is null)
        {
            approval = new ParentApproval
            {
                Id = Guid.NewGuid(),
                ParentId = parentId
            };

            _dbContext.ParentApprovals.Add(approval);
        }

        approval.ContentId = content.Id;
        approval.ContentVersion = content.Version;
        approval.Decision = decision;
        approval.DecidedAt = DateTime.UtcNow;
        approval.IpAddress = LimitLength(ipAddress, 45);

        await _dbContext.SaveChangesAsync(cancellationToken);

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
        var activeContentId = await _dbContext.ApprovalContents
            .Where(x => x.IsActive)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (activeContentId is null)
        {
            return false;
        }

        return await _dbContext.ParentApprovals
            .AnyAsync(
                x => x.ParentId == parentId &&
                     x.ContentId == activeContentId &&
                     x.Decision == ApprovalDecision.approved,
                cancellationToken);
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
