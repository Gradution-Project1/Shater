namespace Module.User.Application.Common.Abstractions;

public interface IRepository<TEntity>
    where TEntity : class
{
    void Add(TEntity entity);

    void Update(TEntity entity);

    Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default);
}
