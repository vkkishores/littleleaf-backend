namespace LittleLeaf.Domain.Entities;

public class Rental
{
    public Guid RentalId { get; set; }
    public Guid ListingId { get; set; }
    public Guid RenterId { get; set; }
    public Guid OwnerId { get; set; }
    public int Quantity { get; set; }
    public string RentalFrequency { get; set; } = string.Empty;
    public int RentalPeriodCount { get; set; }
    public DateOnly RentalStartDate { get; set; }
    public DateOnly ExpectedReturnDate { get; set; }
    public DateTimeOffset? ActualHandoverDate { get; set; }
    public DateTimeOffset? ActualReturnDate { get; set; }
    public decimal RentalAmountPerPeriod { get; set; }
    public decimal DepositPerCopy { get; set; }
    public decimal RentalTotal { get; set; }
    public decimal DepositTotal { get; set; }
    public decimal TotalPayable { get; set; }
    public string Status { get; set; } = "REQUESTED";
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public DateTimeOffset? RejectedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
