using Blueshift.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Blueshift.Tests;

/// <summary>
/// Tests the CSV to SQLite import end to end, using a real SQLite database held in memory
/// (so nothing touches blueshift.db) and a small CSV file written for each test.
/// </summary>
public sealed class SalesImporterTests : IDisposable
{
    private const string Header = "Customer,Product,Date,Volume,NetSales";

    // An in-memory SQLite database only lives while its connection is open, so keep one open per test.
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _db;
    private readonly string _csvPath = Path.GetTempFileName();

    public SalesImporterTests()
    {
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
    }

    // xUnit creates a new instance of this class for every test, and calls Dispose after each one.
    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
        File.Delete(_csvPath);
    }

    private void WriteCsv(params string[] rows) => File.WriteAllLines(_csvPath, [Header, .. rows]);

    [Fact]
    public void ImportsEveryRowWithItsValues()
    {
        WriteCsv(
            "Customer A,40146,2020-01-01,9.0,248.4",
            "Customer B,41136,2021-06-30,-6.0,-28.8");

        SalesImporter.ImportIfEmpty(_db, _csvPath);

        var sales = _db.Sales.OrderBy(s => s.Date).ToList();
        Assert.Equal(2, sales.Count);

        Assert.Equal("Customer A", sales[0].Customer);
        Assert.Equal("40146", sales[0].Product); // product codes stay text, not numbers
        Assert.Equal(new DateOnly(2020, 1, 1), sales[0].Date);
        Assert.Equal(9.0, sales[0].Volume);
        Assert.Equal(248.4, sales[0].NetSales);

        Assert.Equal(-6.0, sales[1].Volume); // returns (negative volume) are kept, not dropped
    }

    [Fact]
    public void DoesNothingIfTheDatabaseAlreadyHasSales()
    {
        WriteCsv("Customer A,40146,2020-01-01,9.0,248.4");

        SalesImporter.ImportIfEmpty(_db, _csvPath);
        SalesImporter.ImportIfEmpty(_db, _csvPath); // e.g. the app restarting

        Assert.Equal(1, _db.Sales.Count());
    }

    [Fact]
    public void FlagsPromotionsDuringImport()
    {
        // 30 days at $10 a unit, then one day at $8 a unit (20% off).
        var regularDays = Enumerable.Range(0, 30)
            .Select(d => $"Customer A,40146,{new DateOnly(2022, 1, 1).AddDays(d):yyyy-MM-dd},10,100");
        WriteCsv([.. regularDays, "Customer A,40146,2022-01-31,10,80"]);

        SalesImporter.ImportIfEmpty(_db, _csvPath);

        var discounted = _db.Sales.Single(s => s.Date == new DateOnly(2022, 1, 31));
        Assert.True(discounted.IsPromo);
        Assert.Equal(1, _db.Sales.Count(s => s.IsPromo));
    }
}
