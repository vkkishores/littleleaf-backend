namespace LittleLeaf.Domain.Entities;

public class BookListing
{
    public Guid ListingId { get; set; }
    public Guid BookId { get; set; }
    public Guid OwnerId { get; set; }
    public Guid? PickupAddressId { get; set; }
    public string Condition { get; set; } = string.Empty;
    public decimal BookCost { get; set; }
    public decimal RentalAmount { get; set; }
    public string RentalFrequency { get; set; } = string.Empty;
    public decimal DepositAmount { get; set; }
    public int TotalQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public string Status { get; set; } = "DRAFT";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
