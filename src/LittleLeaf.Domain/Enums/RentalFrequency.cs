namespace LittleLeaf.Domain.Enums;

public static class RentalFrequency
{
    public const string Daily = "DAILY";
    public const string Weekly = "WEEKLY";
    public const string BiWeekly = "BI_WEEKLY";
    public const string Monthly = "MONTHLY";

    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        Daily, Weekly, BiWeekly, Monthly
    };

    public static bool IsValid(string value) => All.Contains(value);

    public static int DaysPerPeriod(string frequency) => frequency.ToUpperInvariant() switch
    {
        Daily => 1,
        Weekly => 7,
        BiWeekly => 14,
        Monthly => 30,
        _ => throw new ArgumentException($"Unsupported rental frequency: {frequency}")
    };
}
