using Blueshift.Models;

namespace Blueshift.Promotions;

/// <summary>
/// Flags promotional sales by comparing each day against that customer + product's own recent history.
///
/// A sale is a promotion if EITHER:
///   1. Discount: its unit price (NetSales / Volume) is at least 5% below the regular price, where the
///      regular price is the 75th percentile of unit prices over the previous 90 days; OR
///   2. Volume spike: its volume is at least 3x the median volume over the previous 90 days.
///
/// It never flags:
///   - returns / credits (volume or net sales of zero or less): these aren't sales at a price, and
///   - days with too little history to form a baseline (e.g. a product's first couple of weeks).
///
/// Only earlier days are used (a trailing window), so a day is judged on what was known at the time,
/// the same way a live system would have to.
/// </summary>
public static class PromoDetector
{
    /// <summary>
    /// Sets <see cref="Sale.IsPromo"/> on every sale passed in. Sales can be in any order and mix any
    /// customers and products; each customer + product pair is assessed against its own history,
    /// because prices differ a lot between products ($4.50 vs $27.60) and slightly between customers.
    /// </summary>
    public static void FlagPromotions(IEnumerable<Sale> sales, PromoDetectionOptions? options = null)
    {
        options ??= PromoDetectionOptions.Default;

        foreach (var series in sales.GroupBy(s => (s.Customer, s.Product)))
        {
            FlagSeries(series.OrderBy(s => s.Date).ToList(), options);
        }
    }

    /// <summary>Flags one customer + product's sales, which must be sorted oldest first.</summary>
    private static void FlagSeries(List<Sale> series, PromoDetectionOptions options)
    {
        // Index of the oldest sale still inside the lookback window. Because the series is sorted,
        // this only ever moves forward, so we don't rescan from the start for every day.
        var windowStart = 0;

        for (var i = 0; i < series.Count; i++)
        {
            var sale = series[i];
            sale.IsPromo = false;

            if (!IsPricedSale(sale)) continue;

            // Slide the window start forward past anything older than the lookback period.
            var earliest = sale.Date.AddDays(-options.LookbackDays);
            while (series[windowStart].Date < earliest) windowStart++;

            // Baseline = earlier priced sales in the window (excludes today and any returns/credits).
            var history = series
                .Skip(windowStart)
                .Take(i - windowStart)
                .Where(IsPricedSale)
                .ToList();

            if (history.Count < options.MinimumHistory) continue;

            var regularPrice = Percentile(history.Select(UnitPrice), options.RegularPricePercentile);
            var typicalVolume = Percentile(history.Select(s => s.Volume), 0.5); // median

            var isDiscounted = UnitPrice(sale) <= regularPrice * (1 - options.DiscountThreshold);
            var isVolumeSpike = sale.Volume >= typicalVolume * options.VolumeSpikeMultiplier;

            sale.IsPromo = isDiscounted || isVolumeSpike;
        }
    }

    /// <summary>
    /// A normal sale with a meaningful price. Rows with zero/negative volume or net sales are returns,
    /// credits or adjustments: their "unit price" is meaningless, so they're neither judged nor used
    /// as baseline.
    /// </summary>
    private static bool IsPricedSale(Sale sale) => sale.Volume > 0 && sale.NetSales > 0;

    private static double UnitPrice(Sale sale) => sale.NetSales / sale.Volume;

    /// <summary>
    /// The value below which a given fraction of the data falls (0.5 = median, 0.75 = 75th percentile),
    /// interpolating between the two nearest values. Same method as Excel's PERCENTILE.INC.
    /// </summary>
    internal static double Percentile(IEnumerable<double> values, double fraction)
    {
        var sorted = values.Order().ToArray();
        if (sorted.Length == 0) throw new ArgumentException("Need at least one value.", nameof(values));

        var position = (sorted.Length - 1) * fraction;
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);

        return sorted[lower] + (sorted[upper] - sorted[lower]) * (position - lower);
    }
}
