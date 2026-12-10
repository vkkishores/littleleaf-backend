using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Application.Abstractions.Persistence;

public interface ICommunityRepository
{
    Task<IReadOnlyList<Community>> GetActiveAsync(string? search = null, CancellationToken cancellationToken = default);
    Task<Community?> GetByIdAsync(Guid communityId, CancellationToken cancellationToken = default);
    Task<Community?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<Community> InsertAsync(Community community, CancellationToken cancellationToken = default);
}
