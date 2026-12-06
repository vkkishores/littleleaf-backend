using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Application.Listings;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.Application.Discovery;

public sealed record DiscoveryListingDto(
    Guid ListingId,
    Guid BookId,
    string Title,
    string Author,
    string? Isbn,
    string? Genre,
    string? Description,
    string? CoverImageUrl,
    Guid OwnerId,
    string OwnerName,
    string? OwnerProfileImageUrl,
    string Condition,
    decimal BookCost,
    decimal RentalAmount,
    string RentalFrequency,
    decimal DepositAmount,
    int TotalQuantity,
    int AvailableQuantity,
    string Status,
    DateTimeOffset CreatedAt,
    double? DistanceKm,
    IReadOnlyList<ListingImageDto> Images);

public interface IDiscoveryService
{
    Task<PagedResult<DiscoveryListingDto>> SearchAsync(DiscoveryQuery query, CancellationToken cancellationToken = default);
    Task<DiscoveryListingDto> GetByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default);
}

public sealed class DiscoveryService : IDiscoveryService
{
    private readonly IListingRepository _listingRepository;
    private readonly IListingImageRepository _imageRepository;
    private readonly IUserAddressRepository _addressRepository;
    private readonly ICurrentUserService _currentUser;

    public DiscoveryService(
        IListingRepository listingRepository,
        IListingImageRepository imageRepository,
        IUserAddressRepository addressRepository,
        ICurrentUserService currentUser)
    {
        _listingRepository = listingRepository;
        _imageRepository = imageRepository;
        _addressRepository = addressRepository;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<DiscoveryListingDto>> SearchAsync(DiscoveryQuery query, CancellationToken cancellationToken = default)
    {
        var effective = query;
        if (query.RadiusKm is > 0 && (query.Latitude is null || query.Longitude is null) && _currentUser.IsAuthenticated)
        {
            var address = await _addressRepository.GetDefaultByUserIdAsync(_currentUser.GetRequiredUserId(), cancellationToken);
            if (address?.Latitude is not null && address.Longitude is not null)
            {
                effective = new DiscoveryQuery
                {
                    Search = query.Search,
                    Genre = query.Genre,
                    Condition = query.Condition,
                    RentalFrequency = query.RentalFrequency,
                    MinRentalAmount = query.MinRentalAmount,
                    MaxRentalAmount = query.MaxRentalAmount,
                    MinDepositAmount = query.MinDepositAmount,
                    MaxDepositAmount = query.MaxDepositAmount,
                    AvailableOnly = query.AvailableOnly,
                    Latitude = address.Latitude,
                    Longitude = address.Longitude,
                    RadiusKm = query.RadiusKm,
                    SortBy = query.SortBy,
                    Page = query.Page,
                    PageSize = query.PageSize
                };
            }
        }

        var page = Math.Max(effective.Page, 1);
        var pageSize = Math.Clamp(effective.PageSize, 1, 100);
        effective = new DiscoveryQuery
        {
            Search = effective.Search,
            Genre = effective.Genre,
            Condition = effective.Condition,
            RentalFrequency = effective.RentalFrequency,
            MinRentalAmount = effective.MinRentalAmount,
            MaxRentalAmount = effective.MaxRentalAmount,
            MinDepositAmount = effective.MinDepositAmount,
            MaxDepositAmount = effective.MaxDepositAmount,
            AvailableOnly = effective.AvailableOnly,
            Latitude = effective.Latitude,
            Longitude = effective.Longitude,
            RadiusKm = effective.RadiusKm,
            SortBy = effective.SortBy,
            Page = page,
            PageSize = pageSize
        };

        var (items, total) = await _listingRepository.DiscoverAsync(effective, cancellationToken);
        var dtos = new List<DiscoveryListingDto>();
        foreach (var item in items)
            dtos.Add(await ToDtoAsync(item, cancellationToken));

        return new PagedResult<DiscoveryListingDto>
        {
            Items = dtos,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<DiscoveryListingDto> GetByListingIdAsync(Guid listingId, CancellationToken cancellationToken = default)
    {
        var item = await _listingRepository.GetDiscoveryByIdAsync(listingId, cancellationToken)
                   ?? throw new NotFoundException("Listing not found.");
        return await ToDtoAsync(item, cancellationToken);
    }

    private async Task<DiscoveryListingDto> ToDtoAsync(DiscoveryListingRow row, CancellationToken cancellationToken)
    {
        var images = await _imageRepository.GetByListingIdAsync(row.ListingId, cancellationToken);
        var ownerName = string.IsNullOrWhiteSpace(row.OwnerLastName)
            ? row.OwnerFirstName
            : $"{row.OwnerFirstName} {row.OwnerLastName}";

        return new DiscoveryListingDto(
            row.ListingId,
            row.BookId,
            row.Title,
            row.Author,
            row.Isbn,
            row.Genre,
            row.Description,
            row.CoverImageUrl,
            row.OwnerId,
            ownerName,
            row.OwnerProfileImageUrl,
            row.Condition,
            row.BookCost,
            row.RentalAmount,
            row.RentalFrequency,
            row.DepositAmount,
            row.TotalQuantity,
            row.AvailableQuantity,
            row.Status,
            row.CreatedAt,
            row.DistanceKm,
            images.Select(i => new ListingImageDto(i.ImageId, i.ListingId, i.ImageUrl, i.DisplayOrder, i.IsCover)).ToList());
    }
}
