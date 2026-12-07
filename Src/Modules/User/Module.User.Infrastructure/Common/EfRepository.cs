using Microsoft.EntityFrameworkCore;
using Module.User.Application.Common.Abstractions;
using Module.User.Infrastructure.Persistence;

namespace Module.User.Infrastructure.Common;

public abstract class EfRepository<TEntity> : IRepository<TEntity>
    where TEntity : class
{
    protected readonly UserDbContext DbContext;

    protected EfRepository(UserDbContext dbContext)
    {
        DbContext = dbContext;
    }

    protected DbSet<TEntity> Set => DbContext.Set<TEntity>();

    public async Task AddAsync(
        TEntity entity,
        CancellationToken cancellationToken = default)
    {
        Set.Add(entity);

        await DbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        TEntity entity,
        CancellationToken cancellationToken = default)
    {
        Set.Update(entity);

        await DbContext.SaveChangesAsync(cancellationToken);
    }
}
