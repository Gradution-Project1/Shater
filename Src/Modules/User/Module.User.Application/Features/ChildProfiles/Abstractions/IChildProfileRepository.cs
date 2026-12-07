using Module.User.Application.Common.Abstractions;
using Module.User.Domain.Models;

namespace Module.User.Application.Features.ChildProfiles.Abstractions;

public interface IChildProfileRepository : IRepository<ChildProfile>
{
    Task<int> CountByParentAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChildProfile>> GetByParentIdAsync(
        Guid parentId,
        CancellationToken cancellationToken = default);

    Task<ChildProfile?> GetByIdAsync(
        Guid childId,
        CancellationToken cancellationToken = default);
}
