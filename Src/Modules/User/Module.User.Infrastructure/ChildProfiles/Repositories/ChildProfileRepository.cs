using Microsoft.EntityFrameworkCore;
using Module.User.Application.Features.ChildProfiles.Abstractions;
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

    public async Task<IReadOnlyList<ChildProfile>> GetByParentIdAsync(
        Guid parentId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.ChildProfiles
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
        return _dbContext.ChildProfiles
            .SingleOrDefaultAsync(x => x.Id == childId, cancellationToken);
    }

    public async Task AddAsync(
        ChildProfile childProfile,
        CancellationToken cancellationToken = default)
    {
        _dbContext.ChildProfiles.Add(childProfile);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        ChildProfile childProfile,
        CancellationToken cancellationToken = default)
    {
        _dbContext.ChildProfiles.Update(childProfile);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
