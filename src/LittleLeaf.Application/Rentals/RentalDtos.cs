namespace LittleLeaf.Application.Rentals;

public sealed record CreateRentalRequest(
    Guid ListingId,
    int Quantity,
    DateOnly RentalStartDate,
    DateOnly? ExpectedReturnDate,
    int? RentalPeriodCount);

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
