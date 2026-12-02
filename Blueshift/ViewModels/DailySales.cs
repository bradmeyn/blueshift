namespace Blueshift.ViewModels;

/// <summary>Total volume and net sales for a single day, after filters are applied.</summary>
public record DailySales(DateOnly Date, double Volume, double NetSales);
