namespace LittleLeaf.Domain.Entities;

public class Payment
{
    public Guid PaymentId { get; set; }
    public Guid RentalId { get; set; }
    public Guid UserId { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentStatus { get; set; } = "PENDING";
    public string? PaymentMethod { get; set; }
    public string? ProviderReference { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
