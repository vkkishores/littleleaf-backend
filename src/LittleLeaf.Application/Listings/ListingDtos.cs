namespace LittleLeaf.Application.Listings;

public sealed record ListingDto(
    Guid ListingId,
    Guid BookId,
    Guid OwnerId,
    Guid? PickupAddressId,
    string Condition,
    decimal BookCost,
    decimal RentalAmount,
    string RentalFrequency,
    decimal DepositAmount,
    int TotalQuantity,
    int AvailableQuantity,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ListingImageDto> Images);

public sealed record ListingImageDto(
    Guid ImageId,
    Guid ListingId,
    string ImageUrl,
    int DisplayOrder,
    bool IsCover);

public sealed record CreateListingRequest(
    Guid BookId,
    Guid? PickupAddressId,
    string Condition,
    decimal BookCost,
    decimal RentalAmount,
    string RentalFrequency,
    decimal DepositAmount,
    int TotalQuantity,
    string? Status);

public sealed record UpdateListingRequest(
    Guid? PickupAddressId,
    string Condition,
    decimal BookCost,
    decimal RentalAmount,
    string RentalFrequency,
    decimal DepositAmount,
    int TotalQuantity,
    int AvailableQuantity);

public sealed record UpdateListingStatusRequest(string Status);

public sealed record OwnerListingSummaryDto(
    int TotalListings,
    int ActiveListings,
    int InactiveListings,
    int DraftListings);
