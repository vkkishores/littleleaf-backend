namespace LittleLeaf.Domain.Enums;

public static class ListingStatus
{
    public const string Draft = "DRAFT";
    public const string Active = "ACTIVE";
    public const string Inactive = "INACTIVE";

    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        Draft, Active, Inactive
    };

    public static bool IsValid(string value) => All.Contains(value);
}
