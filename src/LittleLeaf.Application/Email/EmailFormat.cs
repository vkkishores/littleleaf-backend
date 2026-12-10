using System.Globalization;

namespace LittleLeaf.Application.Email;

/// <summary>Display formatting shared by email placeholder values.</summary>
public static class EmailFormat
{
    private const string Rupee = "\u20B9";

    public static string Money(decimal amount) =>
        Rupee + amount.ToString("#,0.##", CultureInfo.InvariantCulture);

    public static string FrequencyLabel(string frequency) => frequency.ToUpperInvariant() switch
    {
        "DAILY" => "Daily",
        "WEEKLY" => "Weekly",
        "BI_WEEKLY" => "Bi-weekly",
        "MONTHLY" => "Monthly",
        _ => frequency
    };

    public static string Condition(string condition) =>
        CultureInfo.InvariantCulture.TextInfo.ToTitleCase(condition.Replace('_', ' ').ToLowerInvariant());

    public static string Date(DateOnly date) => date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

    public static string DateTimeUtc(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture) + " UTC";

    public static string? FirstNonBlank(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();

    public static string JoinNonBlank(string separator, params string?[] parts) =>
        string.Join(separator, parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));
}
