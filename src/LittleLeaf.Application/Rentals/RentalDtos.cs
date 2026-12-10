namespace LittleLeaf.Application.Rentals;

/// <summary>
/// Optional fields default when omitted:
/// Quantity = 1, RentalStartDate = today (UTC), ExpectedReturnDate = RentalStartDate + 7 days
/// (or derived from RentalPeriodCount when that is supplied).
/// </summary>
public sealed record CreateRentalRequest(
    Guid ListingId,
    int? Quantity = null,
    DateOnly? RentalStartDate = null,
    DateOnly? ExpectedReturnDate = null,
    int? RentalPeriodCount = null);

public sealed record RentalDto(
    Guid RentalId,
    Guid ListingId,
    Guid BookId,
    string BookTitle,
    string? BookCoverImageUrl,
    Guid RenterId,
    string RenterName,
    Guid OwnerId,
    string OwnerName,
    int Quantity,
    string RentalFrequency,
    int RentalPeriodCount,
    DateOnly RentalStartDate,
    DateOnly ExpectedReturnDate,
    DateTimeOffset? ActualHandoverDate,
    DateTimeOffset? ActualReturnDate,
    decimal RentalAmountPerPeriod,
    decimal DepositPerCopy,
    decimal RentalTotal,
    decimal DepositTotal,
    decimal TotalPayable,
    string Status,
    DateTimeOffset RequestedAt);

public sealed record RentalActionRequest(string? Remarks);
