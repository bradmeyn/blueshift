# Sales volume dashboard

A single-page web app that imports the sales data from `Problem2.csv` into SQLite and charts daily volume over
time, with filters for customer, product and year, and an option to hide or only show promotional sales.

Built with ASP.NET Core (Razor Pages) on .NET 10, Entity Framework Core with SQLite, and Chart.js.
See [notes.md](notes.md) for how it works, the promotion detection rule and the trade-offs.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- An internet connection when viewing the page (Chart.js and the fonts are loaded from CDNs)

## Run the app

From this folder:

```bash
dotnet run --project Blueshift
```

Then open the URL it prints, normally **http://localhost:5081**.

On first run the app creates `Blueshift/blueshift.db` and imports `Blueshift/Data/Problem2.csv` into it, flagging
promotional sales as it goes. This takes a second or two; later runs reuse the database.

To re-import from scratch (for example after changing the promotion rule), stop the app and delete the database
files, then run it again:

```bash
rm Blueshift/blueshift.db*
```

## Run the tests

From this folder:

```bash
dotnet test
```

This builds both projects and runs the xUnit tests in `Blueshift.Tests`:

- `PromoDetectorTests`: the promotion rule (discounts, volume spikes, long promotions, returns, per-product baselines)
- `SalesImporterTests`: the CSV import, end to end, using an in-memory SQLite database
- `MultiSelectFilterTests`: the text on the customer and product filter buttons

## Using the dashboard

- **Customer / Product:** tick one or more and press **Apply**. Nothing ticked means all.
- **Year** and **Promotions** (all sales / exclude promotions / promotions only) apply as soon as they change.
- **Chart / Table** switches between the chart and a day-by-day table.
- The current selection is kept in the URL, so a filtered view can be bookmarked or shared.

## Project layout

```
Blueshift/                 Web app
  Data/                    AppDbContext, SalesImporter (CSV -> SQLite), Problem2.csv
  Models/                  Sale (database entity)
  Promotions/              PromoDetector and its thresholds
  ViewModels/              Shapes of data for the page
  Pages/                   Index page (filters, figures, chart, table) and shared layout
  wwwroot/css/site.css     Styles
Blueshift.Tests/           xUnit tests
Blueshift.slnx             Solution file
```
