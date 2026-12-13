using Microsoft.EntityFrameworkCore;
using Module.User.Application.Common.Abstractions;
using Module.User.Infrastructure.Persistence;

namespace Module.User.Infrastructure.Persistence.Repositories;

public class EfRepository<TEntity> : IRepository<TEntity>
    where TEntity : class
{
    protected readonly UserDbContext DbContext;

    public EfRepository(UserDbContext dbContext)
    {
        DbContext = dbContext;
    }

    protected DbSet<TEntity> Set => DbContext.Set<TEntity>();

    public void Add(TEntity entity)
    {
        Set.Add(entity);
    }

    public void Update(TEntity entity)
    {
        Set.Update(entity);
    }

    public Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        return DbContext.SaveChangesAsync(cancellationToken);
    }
}
