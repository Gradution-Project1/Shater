using Microsoft.EntityFrameworkCore;
using Module.User.Application.Features.ChildProfiles;
using Module.User.Domain.Models;
using Module.User.Infrastructure.Persistence;

namespace Module.User.Infrastructure.ChildProfiles.Repositories;

public class ChildProfileRepository : IChildProfileRepository
{
    private readonly UserDbContext _dbContext;

    public ChildProfileRepository(UserDbContext dbContext)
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

    public Task<int> CountByParentAsync(
        Guid parentId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.ChildProfiles
            .CountAsync(x => x.ParentId == parentId, cancellationToken);
    }

    public async Task AddAsync(
        ChildProfile childProfile,
        CancellationToken cancellationToken = default)
    {
        _dbContext.ChildProfiles.Add(childProfile);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
