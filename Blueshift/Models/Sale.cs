

namespace Blueshift.Models;

public class Sale
{
    public int Id { get; set; }
    public string Customer { get; set; } = "";
    public string Product { get; set; } = "";
    public DateOnly Date { get; set; }
    public double Volume { get; set; }
    public double NetSales { get; set; }
    public bool IsPromo { get; set; }
}
