namespace Module.User.Application.Common.Abstractions;

public interface IUserRepository
{
    Task<bool> ExistsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
