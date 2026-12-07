using Microsoft.EntityFrameworkCore;
using Module.User.Application.Features.Approvals.Abstractions;
using Module.User.Domain.Enums;
using Module.User.Domain.Models;
using Module.User.Infrastructure.Persistence;

namespace Module.User.Infrastructure.Approvals.Repositories;

public class ParentApprovalRepository : IParentApprovalRepository
{
    private readonly UserDbContext _dbContext;

    public ParentApprovalRepository(UserDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ParentExistsAsync(
        Guid parentId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .AnyAsync(x => x.Id == parentId, cancellationToken);
    }

    public Task<ApprovalContent?> GetActiveContentAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.ApprovalContents
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<ApprovalContent?> GetActiveContentAsync(
        Guid contentId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.ApprovalContents
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == contentId && x.IsActive,
                cancellationToken);
    }

    public Task<ParentApproval?> GetByParentIdAsync(
        Guid parentId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.ParentApprovals
            .SingleOrDefaultAsync(x => x.ParentId == parentId, cancellationToken);
    }

    public Task<bool> HasApprovedAsync(
        Guid parentId,
        Guid contentId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.ParentApprovals
            .AnyAsync(
                x => x.ParentId == parentId &&
                     x.ContentId == contentId &&
                     x.Decision == ApprovalDecision.approved,
                cancellationToken);
    }

    public async Task AddAsync(
        ParentApproval approval,
        CancellationToken cancellationToken = default)
    {
        _dbContext.ParentApprovals.Add(approval);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        ParentApproval approval,
        CancellationToken cancellationToken = default)
    {
        _dbContext.ParentApprovals.Update(approval);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
