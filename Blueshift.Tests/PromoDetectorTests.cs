using Blueshift.Models;
using Blueshift.Promotions;

namespace Blueshift.Tests;

/// <summary>
/// Tests for the promotion rule. Each test builds a small, made-up daily history for one customer + product
/// where the right answer is obvious, then checks which days get flagged.
/// </summary>
public class PromoDetectorTests
{
    private static readonly DateOnly FirstDay = new(2022, 1, 1);

    /// <summary>One day's sale: <paramref name="day"/> days after FirstDay, at a given volume and unit price.</summary>
    private static Sale Day(int day, double volume, double unitPrice, string customer = "Customer A", string product = "40146") =>
        new()
        {
            Customer = customer,
            Product = product,
            Date = FirstDay.AddDays(day),
            Volume = volume,
            NetSales = volume * unitPrice,
        };

    /// <summary>A run of consecutive days at the same volume and price, starting at <paramref name="startDay"/>.</summary>
    private static List<Sale> Days(int startDay, int count, double volume, double unitPrice, string product = "40146") =>
        Enumerable.Range(startDay, count).Select(d => Day(d, volume, unitPrice, product: product)).ToList();

    [Fact]
    public void SteadyPriceAndVolume_IsNeverFlagged()
    {
        var sales = Days(0, 60, volume: 10, unitPrice: 10.00);

        PromoDetector.FlagPromotions(sales);

        Assert.All(sales, s => Assert.False(s.IsPromo));
    }

    [Theory]
    [InlineData(9.00, true)]  // 10% below the regular $10: a discount
    [InlineData(9.60, false)] // only 4% below: normal price noise, not a promotion
    [InlineData(11.00, false)] // a price rise is never a promotion
    public void PriceAtLeast5PercentBelowRegular_IsFlagged(double todaysPrice, bool expectedPromo)
    {
        var sales = Days(0, 30, volume: 10, unitPrice: 10.00);
        var today = Day(30, volume: 10, todaysPrice);
        sales.Add(today);

        PromoDetector.FlagPromotions(sales);

        Assert.Equal(expectedPromo, today.IsPromo);
    }

    [Theory]
    [InlineData(30, true)]  // 3x the usual 10 units: a spike
    [InlineData(29, false)] // just under 3x: busy day, not a promotion
    public void VolumeAtLeast3TimesTypical_IsFlagged_EvenAtFullPrice(double todaysVolume, bool expectedPromo)
    {
        var sales = Days(0, 30, volume: 10, unitPrice: 10.00);
        var today = Day(30, todaysVolume, unitPrice: 10.00);
        sales.Add(today);

        PromoDetector.FlagPromotions(sales);

        Assert.Equal(expectedPromo, today.IsPromo);
    }

    [Fact]
    public void LongPromotion_StaysFlaggedForItsWholeLength()
    {
        // 120 days at $10, then a 60-day promotion at $8. Near the end of the promotion, most of the
        // 90-day history is promotion days, so a baseline using the median price would start treating
        // $8 as "normal" and stop flagging it. The 75th percentile stays at the regular $10.
        var regular = Days(0, 120, volume: 10, unitPrice: 10.00);
        var promotion = Days(120, 60, volume: 10, unitPrice: 8.00);

        PromoDetector.FlagPromotions([.. regular, .. promotion]);

        Assert.All(promotion, s => Assert.True(s.IsPromo));
        Assert.All(regular, s => Assert.False(s.IsPromo));
    }

    [Fact]
    public void PermanentPriceCut_StopsBeingFlaggedOnceItIsTheNewNormal()
    {
        // Documents a known limitation: a lasting price cut looks like a promotion at first, but once the
        // 90-day window is mostly the new price, it's treated as the regular price.
        var before = Days(0, 100, volume: 10, unitPrice: 10.00);
        var after = Days(100, 100, volume: 10, unitPrice: 8.00);

        PromoDetector.FlagPromotions([.. before, .. after]);

        Assert.True(after.First().IsPromo);
        Assert.False(after.Last().IsPromo);
    }

    [Fact]
    public void ReturnsAndCredits_AreNeverFlagged()
    {
        var sales = Days(0, 30, volume: 10, unitPrice: 10.00);
        var refund = new Sale { Customer = "Customer A", Product = "40146", Date = FirstDay.AddDays(30), Volume = -50, NetSales = -500 };
        var credit = new Sale { Customer = "Customer A", Product = "40146", Date = FirstDay.AddDays(31), Volume = 0, NetSales = -120 };
        sales.AddRange([refund, credit]);

        PromoDetector.FlagPromotions(sales);

        Assert.False(refund.IsPromo);
        Assert.False(credit.IsPromo);
    }

    [Fact]
    public void ReturnsDontDistortTheBaseline()
    {
        // A big return in the history shouldn't make the next normal day look like a spike or a discount.
        var sales = Days(0, 30, volume: 10, unitPrice: 10.00);
        sales.Add(new Sale { Customer = "Customer A", Product = "40146", Date = FirstDay.AddDays(30), Volume = -500, NetSales = -5000 });
        var nextDay = Day(31, volume: 10, unitPrice: 10.00);
        sales.Add(nextDay);

        PromoDetector.FlagPromotions(sales);

        Assert.False(nextDay.IsPromo);
    }

    [Fact]
    public void FirstFewDays_AreNotJudged_BecauseThereIsNoBaselineYet()
    {
        // Day 10 is half price, but with only 10 earlier days (fewer than the 14 needed) there's
        // no reliable "regular price" to compare against.
        var sales = Days(0, 10, volume: 10, unitPrice: 10.00);
        var earlyDiscount = Day(10, volume: 10, unitPrice: 5.00);
        sales.Add(earlyDiscount);

        PromoDetector.FlagPromotions(sales);

        Assert.False(earlyDiscount.IsPromo);
    }

    [Fact]
    public void EachProductIsComparedWithItsOwnHistory()
    {
        // A cheap product and an expensive one sold on the same days. If they shared a baseline,
        // every $5 sale would look like a big discount on the $20 product's price.
        var cheap = Days(0, 40, volume: 10, unitPrice: 5.00, product: "CHEAP");
        var expensive = Days(0, 40, volume: 10, unitPrice: 20.00, product: "EXPENSIVE");

        PromoDetector.FlagPromotions([.. cheap, .. expensive]);

        Assert.All(cheap, s => Assert.False(s.IsPromo));
        Assert.All(expensive, s => Assert.False(s.IsPromo));
    }

    [Fact]
    public void InputOrder_DoesNotMatter()
    {
        var sales = Days(0, 30, volume: 10, unitPrice: 10.00);
        var discounted = Day(30, volume: 10, unitPrice: 8.00);
        sales.Add(discounted);
        sales.Reverse(); // newest first

        PromoDetector.FlagPromotions(sales);

        Assert.True(discounted.IsPromo);
    }

    [Fact]
    public void Thresholds_CanBeChangedThroughOptions()
    {
        // With a 10% threshold, a 5% discount no longer counts.
        var sales = Days(0, 30, volume: 10, unitPrice: 10.00);
        var today = Day(30, volume: 10, unitPrice: 9.40);
        sales.Add(today);

        PromoDetector.FlagPromotions(sales, new PromoDetectionOptions { DiscountThreshold = 0.10 });

        Assert.False(today.IsPromo);
    }

    [Theory]
    [InlineData(0.5, 2.5)]   // median of 1,2,3,4 is halfway between 2 and 3
    [InlineData(0.75, 3.25)] // three quarters of the way along
    [InlineData(0.0, 1.0)]   // lowest value
    [InlineData(1.0, 4.0)]   // highest value
    public void Percentile_InterpolatesBetweenValues(double fraction, double expected)
    {
        var result = PromoDetector.Percentile([4, 1, 3, 2], fraction); // unsorted on purpose

        Assert.Equal(expected, result, precision: 10);
    }

    [Fact]
    public void Percentile_OfNoValues_Throws()
    {
        Assert.Throws<ArgumentException>(() => PromoDetector.Percentile([], 0.5));
    }
}
