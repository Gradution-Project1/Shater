using Microsoft.EntityFrameworkCore;
using Module.User.Application.Features.Approvals.Abstractions;
using Module.User.Domain.Enums;
using Module.User.Domain.Models;
using Module.User.Infrastructure.Common;
using Module.User.Infrastructure.Persistence;

namespace Module.User.Infrastructure.Approvals.Repositories;

public class ParentApprovalRepository
    : EfRepository<ParentApproval>, IParentApprovalRepository
{
    public ParentApprovalRepository(UserDbContext dbContext)
        : base(dbContext)
    {
    }

    public Task<ApprovalContent?> GetActiveContentAsync(
        CancellationToken cancellationToken = default)
    {
        return DbContext.ApprovalContents
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<ApprovalContent?> GetActiveContentAsync(
        Guid contentId,
        CancellationToken cancellationToken = default)
    {
        return DbContext.ApprovalContents
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == contentId && x.IsActive,
                cancellationToken);
    }

    public Task<ParentApproval?> GetByParentIdAsync(
        Guid parentId,
        CancellationToken cancellationToken = default)
    {
        return DbContext.ParentApprovals
            .SingleOrDefaultAsync(x => x.ParentId == parentId, cancellationToken);
    }

    public Task<bool> HasApprovedAsync(
        Guid parentId,
        Guid contentId,
        CancellationToken cancellationToken = default)
    {
        return DbContext.ParentApprovals
            .AnyAsync(
                x => x.ParentId == parentId &&
                     x.ContentId == contentId &&
                     x.Decision == ApprovalDecision.approved,
                cancellationToken);
    }
}
