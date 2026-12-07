namespace Module.User.Application.Common.Abstractions;

public interface IRepository<TEntity>
    where TEntity : class
{
    Task AddAsync(
        TEntity entity,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        TEntity entity,
        CancellationToken cancellationToken = default);
}
