# Notes

## What I'd improve with more time

### Reporting features
- **Financial year and quarter view.** Add Australian financial years (Jul–Jun) and quarters to the date range
  filter, and show the change in volume, net sales and average price against the previous period. For quarters I'd
  also compare against the same quarter last year, since sales are seasonal and that's usually the fairer comparison.
  It would need to handle partial periods honestly: the data starts in January 2020, so FY20 only has six months
  and shouldn't be compared against a full year.
- **Volume by product.** A stacked bar per financial year with a colour per product, to show both the total and the
  product mix. Three products make up about 76% of volume, so the smaller ones would be grouped as "Other" to keep
  the colours distinguishable.
- **Show promotions on the chart.** Highlight promotional days (or split each day's volume into promotional and
  regular), and add a "share of volume on promotion" figure. About 19% of sales rows are flagged as promotions but
  they account for roughly half of all volume, which is worth surfacing directly.
- **Date range filter** with quick presets (last 30/90 days, year to date) and a custom from/to, for looking at
  shorter periods than a whole year. Because the data is historical, presets would count back from the latest sale
  rather than today.
- **Multi-select years**, to match the customer and product filters.

### Promotion detection
- **Check it against real data.** The thresholds (5% discount, 3x volume, 90-day lookback, 75th percentile) were
  tuned by inspecting this data set. With a real promotion calendar I'd measure how often it's right and tune from
  there.
- **Detect promotion periods, not just days.** Group consecutive flagged days into a single promotion with a start,
  end and depth of discount, which is closer to how promotions are planned and reported.
- **Record why a day was flagged** (discount, volume spike, or both) and show it in the tooltip and table.
- **Handle permanent price changes.** A lasting price cut is currently flagged as a promotion until it becomes most
  of the 90-day window. Detecting a sustained step change would avoid that.
- **Use a centred window for historical analysis.** Looking at days both before and after gives a better baseline
  when you're analysing the past rather than flagging in real time.

### Engineering
- **Migrations instead of `EnsureCreated()`**, so the schema can change without deleting the database, plus a way
  to re-run promotion detection without a full re-import.
- **Validate the CSV on import** and report rows that are skipped or look wrong (e.g. zero volume with non-zero
  sales), instead of relying on the detector to ignore them.
- **Move the page's JavaScript into its own file** and serve Chart.js locally rather than from a CDN, so the app
  works offline.
- **Filter without page reloads** via a small JSON endpoint, if the data set grew large enough for reloads to feel
  slow.
- **More tests:** integration tests for the page and filters using `WebApplicationFactory` with an in-memory SQLite
  database, and a browser test for the filter interactions.
- **Make the currency configurable.** The CSV doesn't say which currency net sales are in; I've assumed Australian
  dollars.
