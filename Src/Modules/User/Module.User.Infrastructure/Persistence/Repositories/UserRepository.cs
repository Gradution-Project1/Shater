using Microsoft.EntityFrameworkCore;
using Module.User.Application.Common.Abstractions;
using Module.User.Infrastructure.Persistence;

namespace Module.User.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly UserDbContext _dbContext;

    public UserRepository(UserDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .AnyAsync(x => x.Id == userId, cancellationToken);
    }
}
