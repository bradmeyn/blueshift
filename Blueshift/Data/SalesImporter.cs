using System.Globalization;
using CsvHelper;
using Blueshift.Models;

namespace Blueshift.Data;

[CsvRecord]
internal partial record SaleCsvRow(string Customer, string Product, DateOnly Date, double Volume, double NetSales);

public static class SalesImporter
{
 public static void ImportIfEmpty(AppDbContext db, string csvPath)
    {
        // Check if the sales have already been imported
        if (db.Sales.Any()) return;

        // Read the CSV, convert into Sales record
        using var csv = CsvReader.FromFile(csvPath, CsvReaderOptions.Default);

        // Convert into DB Sales objects
        var sales = csv.GetRecords<SaleCsvRow>()
            .Select(row => new Sale
            {
                Customer = row.Customer,
                Product = row.Product,
                Date = row.Date,
                Volume = row.Volume,
                NetSales = row.NetSales,
            })
            .ToList();

        // Save new data
        db.Sales.AddRange(sales);
        db.SaveChanges();

    }
}
