using Module.User.Domain.Models;

namespace Module.User.Application.Features.ChildProfiles;

public interface IChildProfileRepository
{
    Task<bool> ParentExistsAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);

    Task<int> CountByParentAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ChildProfile childProfile,
        CancellationToken cancellationToken = default);
}
