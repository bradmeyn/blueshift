namespace Blueshift.Promotions;

/// <summary>
/// Tuning knobs for <see cref="PromoDetector"/>. Kept in one place so the thresholds are easy to find,
/// explain and change. The defaults were chosen by trying several values against Problem2.csv
/// (see notes.md for the reasoning).
/// </summary>
public sealed record PromoDetectionOptions
{
    public static readonly PromoDetectionOptions Default = new();

    /// <summary>
    /// How many calendar days before a sale are used as its baseline. 90 days is long enough that a
    /// multi-week promotion doesn't become the "normal" price before it ends.
    /// </summary>
    public int LookbackDays { get; init; } = 90;

    /// <summary>
    /// Minimum number of earlier (valid) sales needed in the lookback window before we judge a day.
    /// With less history than this there is no reliable baseline, so the day is not flagged.
    /// </summary>
    public int MinimumHistory { get; init; } = 14;

    /// <summary>
    /// Which percentile of recent unit prices counts as the "regular" (shelf) price.
    /// Promotions only ever pull prices down, so the upper part of the price history is the regular price.
    /// The 75th percentile ignores the occasional odd high price but isn't dragged down by promo days.
    /// </summary>
    public double RegularPricePercentile { get; init; } = 0.75;

    /// <summary>A unit price at least this far below the regular price counts as a discount (0.05 = 5%).</summary>
    public double DiscountThreshold { get; init; } = 0.05;

    /// <summary>Volume at least this many times the median recent volume counts as a spike.</summary>
    public double VolumeSpikeMultiplier { get; init; } = 3.0;
}
