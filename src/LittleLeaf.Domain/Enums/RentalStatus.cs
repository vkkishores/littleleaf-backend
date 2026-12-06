namespace LittleLeaf.Domain.Enums;

public static class RentalStatus
{
    public const string Requested = "REQUESTED";
    public const string Approved = "APPROVED";
    public const string Active = "ACTIVE";
    public const string Returned = "RETURNED";
    public const string Rejected = "REJECTED";
    public const string Cancelled = "CANCELLED";
    public const string Overdue = "OVERDUE";

    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        Requested, Approved, Active, Returned, Rejected, Cancelled, Overdue
    };

    public static readonly HashSet<string> BlockingListingDelete = new(StringComparer.OrdinalIgnoreCase)
    {
        Approved, Active, Overdue
    };

    public static bool IsValid(string value) => All.Contains(value);
}
