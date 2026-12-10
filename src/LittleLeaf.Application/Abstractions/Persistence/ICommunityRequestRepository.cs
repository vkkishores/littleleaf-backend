using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Application.Abstractions.Persistence;

public interface ICommunityRequestRepository
{
    Task<CommunityRequest> InsertAsync(CommunityRequest request, CancellationToken cancellationToken = default);
    Task<CommunityRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CommunityRequest>> GetAllAsync(string? status = null, CancellationToken cancellationToken = default);
    Task UpdateAsync(CommunityRequest request, CancellationToken cancellationToken = default);
}
