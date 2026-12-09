using Module.User.Application.Features.Approvals.Contracts;
using Module.User.Application.Common.Results;

namespace Module.User.Application.Features.Approvals.Services;

public interface IParentApprovalService
{
    Task<Result<ApprovalContentResponse>> GetContentAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);

    Task<Result<ApprovalSubmissionResponse>> SubmitAsync(
        Guid parentId,
        SubmitApprovalRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<bool> HasApprovedAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);
}
