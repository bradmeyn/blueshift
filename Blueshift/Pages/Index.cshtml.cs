using Blueshift.Data;
using Blueshift.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Blueshift.Pages;

public class IndexModel(AppDbContext context) : PageModel
{
    // Filters, bound from the query string. Customer and product can repeat to select several:
    // ?customer=Customer+A&product=40146&product=41136&year=2022&range=90d&view=table
    [BindProperty(SupportsGet = true, Name = "customer")] public List<string> SelectedCustomers { get; set; } = [];
    [BindProperty(SupportsGet = true, Name = "product")] public List<string> SelectedProducts { get; set; } = [];
    [BindProperty(SupportsGet = true)] public int? Year { get; set; }
    [BindProperty(SupportsGet = true)] public string? Range { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }
    [BindProperty(SupportsGet = true)] public string? View { get; set; }

    // Date bounds of the selection before the date range is applied (limits for the date pickers)
    public DateOnly? EarliestDate { get; private set; }
    public DateOnly? LatestDate { get; private set; }

    // Filter options
    public List<string> CustomerOptions { get; private set; } = [];
    public List<string> ProductOptions { get; private set; } = [];
    public List<int> YearOptions { get; private set; } = [];

    public MultiSelectFilter CustomerFilter => new("customer", "Customer", "customers", CustomerOptions, SelectedCustomers);
    public MultiSelectFilter ProductFilter => new("product", "Product", "products", ProductOptions, SelectedProducts);

    // Chart and table data: one row per day
    public List<DailySales> Days { get; private set; } = [];

    // Headline figures for the current selection
    public double TotalVolume => Days.Sum(d => d.Volume);
    public double TotalNetSales => Days.Sum(d => d.NetSales);
    public double? AveragePrice => TotalVolume > 0 ? TotalNetSales / TotalVolume : null;

    public bool ShowTable => View == "table";
    public bool IsCustomRange => Range == DateRange.Custom;
    public bool HasFilters =>
        SelectedCustomers.Count > 0 || SelectedProducts.Count > 0 || Year is not null || Range is not null;

    public async Task OnGetAsync()
    {
        CustomerOptions = await context.Sales.Select(s => s.Customer).Distinct().OrderBy(c => c).ToListAsync();
        ProductOptions = await context.Sales.Select(s => s.Product).Distinct().OrderBy(p => p).ToListAsync();
        YearOptions = await context.Sales.Select(s => s.Date.Year).Distinct().OrderBy(y => y).ToListAsync();

        // Ignore blanks and values that don't exist, so a hand-edited URL can't break the page.
        SelectedCustomers = CustomerOptions.Where(SelectedCustomers.Contains).ToList();
        SelectedProducts = ProductOptions.Where(SelectedProducts.Contains).ToList();

        // Build the query up one optional filter at a time; nothing runs until ToListAsync.
        // Contains on a list becomes SQL "IN (...)".
        var query = context.Sales.AsQueryable();
        if (SelectedCustomers.Count > 0) query = query.Where(s => SelectedCustomers.Contains(s.Customer));
        if (SelectedProducts.Count > 0) query = query.Where(s => SelectedProducts.Contains(s.Product));
        if (Year is not null) query = query.Where(s => s.Date.Year == Year);

        // Date range: presets count back from the latest sale in the selection so far.
        EarliestDate = await query.MinAsync(s => (DateOnly?)s.Date);
        LatestDate = await query.MaxAsync(s => (DateOnly?)s.Date);

        if (LatestDate is { } latest)
        {
            var (from, to) = DateRange.Resolve(Range, latest, From, To);

            // Show the dates actually used, so the custom pickers are filled in after choosing a preset.
            From = from ?? (IsCustomRange ? EarliestDate : null);
            To = to ?? (IsCustomRange ? LatestDate : null);

            if (From is { } f) query = query.Where(s => s.Date >= f);
            if (To is { } t) query = query.Where(s => s.Date <= t);
        }

        Days = await query
            .GroupBy(s => s.Date)
            .OrderBy(g => g.Key) // sort before projecting: EF can't translate OrderBy on a constructed record
            .Select(g => new DailySales(g.Key, g.Sum(s => s.Volume), g.Sum(s => s.NetSales)))
            .ToListAsync();
    }
}
