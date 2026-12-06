namespace LittleLeaf.Domain.Enums;

public static class PaymentStatus
{
    public const string Pending = "PENDING";
    public const string Paid = "PAID";
    public const string Failed = "FAILED";
    public const string RefundPending = "REFUND_PENDING";
    public const string Refunded = "REFUNDED";
    public const string PartiallyRefunded = "PARTIALLY_REFUNDED";
    public const string Withheld = "WITHHELD";
}
