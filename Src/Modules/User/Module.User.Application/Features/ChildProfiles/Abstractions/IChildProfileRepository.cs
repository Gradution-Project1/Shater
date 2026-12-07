using Module.User.Domain.Models;

namespace Module.User.Application.Features.ChildProfiles.Abstractions;

public interface IChildProfileRepository
{
    Task<bool> ParentExistsAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);

    Task<int> CountByParentAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChildProfile>> GetByParentIdAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);

    Task<ChildProfile?> GetByIdAsync(
        Guid childId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ChildProfile childProfile,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        ChildProfile childProfile,
        CancellationToken cancellationToken = default);
}
