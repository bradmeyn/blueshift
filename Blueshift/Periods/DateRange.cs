namespace Blueshift.Models;

/// <summary>
/// Turns a date range choice (a quick-select preset or a custom from/to) into concrete dates.
/// Presets count back from <c>latest</c>, the most recent sale in the current selection, because the
/// data is historical: "last 30 days" measured from today would always be empty.
/// </summary>
public static class DateRange
{
    public const string Custom = "custom";

    /// <summary>Quick-select options in display order: (value, label).</summary>
    public static readonly IReadOnlyList<(string Value, string Label)> Presets =
    [
        ("30d", "Last 30 days"),
        ("90d", "Last 90 days"),
        ("6m", "Last 6 months"),
        ("12m", "Last 12 months"),
        ("ytd", "Year to date"),
    ];

    public static bool IsPreset(string? range) => Presets.Any(p => p.Value == range);

    /// <summary>
    /// Returns the inclusive (from, to) dates for a range choice, or (null, null) for "all dates".
    /// </summary>
    public static (DateOnly? From, DateOnly? To) Resolve(
        string? range, DateOnly latest, DateOnly? customFrom = null, DateOnly? customTo = null)
    {
        return range switch
        {
            "30d" => (latest.AddDays(-29), latest),
            "90d" => (latest.AddDays(-89), latest),
            "6m" => (latest.AddMonths(-6).AddDays(1), latest),
            "12m" => (latest.AddMonths(-12).AddDays(1), latest),
            "ytd" => (new DateOnly(latest.Year, 1, 1), latest),
            Custom => Order(customFrom, customTo),
            _ => (null, null),
        };
    }

    // Accept from/to in either order so a swapped custom range still works.
    private static (DateOnly? From, DateOnly? To) Order(DateOnly? from, DateOnly? to) =>
        from is { } f && to is { } t && f > t ? (t, f) : (from, to);
}
