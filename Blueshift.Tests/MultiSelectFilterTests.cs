using Blueshift.ViewModels;

namespace Blueshift.Tests;

/// <summary>Tests the text shown on the checkbox dropdown button.</summary>
public class MultiSelectFilterTests
{
    private static readonly string[] Products = ["40146", "41136", "43361"];

    private static MultiSelectFilter ProductFilter(params string[] selected) =>
        new("product", "Product", "products", Products, selected);

    [Fact]
    public void NothingTicked_MeansAll() => Assert.Equal("All products", ProductFilter().Summary);

    [Fact]
    public void OneTicked_ShowsItsName() => Assert.Equal("41136", ProductFilter("41136").Summary);

    [Fact]
    public void SeveralTicked_ShowsHowMany() => Assert.Equal("3 products", ProductFilter("40146", "41136", "43361").Summary);
}
