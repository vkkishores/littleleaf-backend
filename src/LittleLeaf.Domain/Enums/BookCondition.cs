namespace LittleLeaf.Domain.Enums;

public static class BookCondition
{
    public const string New = "NEW";
    public const string LikeNew = "LIKE_NEW";
    public const string Good = "GOOD";
    public const string Fair = "FAIR";

    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        New, LikeNew, Good, Fair
    };

    public static bool IsValid(string value) => All.Contains(value);
}
