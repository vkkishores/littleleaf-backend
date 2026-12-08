using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Application.Abstractions.Persistence;

public interface IListingImageRepository
{
    Task<IReadOnlyList<ListingImage>> GetByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default);
    Task<ListingImage?> GetByIdAsync(Guid imageId, CancellationToken cancellationToken = default);
    Task<ListingImage> InsertAsync(ListingImage image, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid imageId, CancellationToken cancellationToken = default);
    Task SetCoverAsync(Guid listingId, Guid imageId, CancellationToken cancellationToken = default);
}
