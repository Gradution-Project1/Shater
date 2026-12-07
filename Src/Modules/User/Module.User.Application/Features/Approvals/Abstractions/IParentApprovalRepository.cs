using Module.User.Domain.Models;

namespace Module.User.Application.Features.Approvals.Abstractions;

public interface IParentApprovalRepository
{
    Task<bool> ParentExistsAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);

    Task<ApprovalContent?> GetActiveContentAsync(
        CancellationToken cancellationToken = default);

    Task<ApprovalContent?> GetActiveContentAsync(
        Guid contentId,
        CancellationToken cancellationToken = default);

    Task<ParentApproval?> GetByParentIdAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);

    Task<bool> HasApprovedAsync(
        Guid parentId,
        Guid contentId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ParentApproval approval,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        ParentApproval approval,
        CancellationToken cancellationToken = default);
}
