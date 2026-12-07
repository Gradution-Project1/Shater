using Module.User.Application.Common.Abstractions;
using Module.User.Domain.Models;

namespace Module.User.Application.Features.Approvals.Abstractions;

public interface IParentApprovalRepository : IRepository<ParentApproval>
{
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
}
