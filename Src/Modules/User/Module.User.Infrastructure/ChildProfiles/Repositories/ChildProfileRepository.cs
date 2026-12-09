using Microsoft.EntityFrameworkCore;
using Module.User.Application.Features.ChildProfiles.Abstractions;
using Module.User.Domain.Models;
using Module.User.Infrastructure.Common;
using Module.User.Infrastructure.Persistence;

namespace Module.User.Infrastructure.ChildProfiles.Repositories;

public class ChildProfileRepository
    : EfRepository<ChildProfile>, IChildProfileRepository
{
    public ChildProfileRepository(UserDbContext dbContext)
        : base(dbContext)
    {
    }

    public Task<int> CountByParentAsync(
        Guid parentId,
        CancellationToken cancellationToken = default)
    {
        return DbContext.ChildProfiles
            .CountAsync(x => x.ParentId == parentId, cancellationToken);
    }

    public async Task<IReadOnlyList<ChildProfile>> GetByParentIdAsync(
        Guid parentId,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.ChildProfiles
            .AsNoTracking()
            .Where(x => x.ParentId == parentId)
            .OrderBy(x => x.Nickname)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<ChildProfile?> GetByIdAsync(
        Guid childId,
        CancellationToken cancellationToken = default)
    {
        return DbContext.ChildProfiles
            .SingleOrDefaultAsync(x => x.Id == childId, cancellationToken);
    }
}
