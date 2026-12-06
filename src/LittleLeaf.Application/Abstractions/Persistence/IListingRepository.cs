using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Application.Abstractions.Persistence;

public interface IListingRepository
{
    Task<BookListing?> GetByIdAsync(Guid listingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookListing>> GetByOwnerIdAsync(Guid ownerId, string? status, string? search, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<DiscoveryListingRow> Items, int TotalCount)> DiscoverAsync(DiscoveryQuery query, CancellationToken cancellationToken = default);
    Task<DiscoveryListingRow?> GetDiscoveryByIdAsync(Guid listingId, CancellationToken cancellationToken = default);
    Task<BookListing> InsertAsync(BookListing listing, CancellationToken cancellationToken = default);
    Task UpdateAsync(BookListing listing, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid listingId, CancellationToken cancellationToken = default);
    Task<bool> TryReserveQuantityAsync(Guid listingId, int quantity, CancellationToken cancellationToken = default);
    Task ReleaseQuantityAsync(Guid listingId, int quantity, CancellationToken cancellationToken = default);
    Task<bool> HasBlockingRentalsAsync(Guid listingId, CancellationToken cancellationToken = default);
    Task<OwnerListingStats> GetOwnerStatsAsync(Guid ownerId, CancellationToken cancellationToken = default);
}

public sealed class DiscoveryQuery
{
    public string? Search { get; init; }
    public string? Genre { get; init; }
    public string? Condition { get; init; }
    public string? RentalFrequency { get; init; }
    public decimal? MinRentalAmount { get; init; }
    public decimal? MaxRentalAmount { get; init; }
    public decimal? MinDepositAmount { get; init; }
    public decimal? MaxDepositAmount { get; init; }
    public bool AvailableOnly { get; init; } = true;
    public decimal? Latitude { get; init; }
    public decimal? Longitude { get; init; }
    public double? RadiusKm { get; init; }
    public string SortBy { get; init; } = "recent";
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed class DiscoveryListingRow
{
    public Guid ListingId { get; set; }
    public Guid BookId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? Isbn { get; set; }
    public string? Genre { get; set; }
    public string? Description { get; set; }
    public string? CoverImageUrl { get; set; }
    public Guid OwnerId { get; set; }
    public string OwnerFirstName { get; set; } = string.Empty;
    public string? OwnerLastName { get; set; }
    public string? OwnerProfileImageUrl { get; set; }
    public string Condition { get; set; } = string.Empty;
    public decimal BookCost { get; set; }
    public decimal RentalAmount { get; set; }
    public string RentalFrequency { get; set; } = string.Empty;
    public decimal DepositAmount { get; set; }
    public int TotalQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public double? DistanceKm { get; set; }
}

public sealed class OwnerListingStats
{
    public int TotalListings { get; set; }
    public int ActiveListings { get; set; }
    public int InactiveListings { get; set; }
    public int DraftListings { get; set; }
}
