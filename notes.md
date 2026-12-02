# Notes

## Approach

The app is a single **ASP.NET Core web app using Razor Pages**, on .NET 10:

- **Razor Pages** renders the page on the server. The filters are a plain HTML form that submits with GET, so the
  current selection lives in the URL (e.g. `?customer=Customer+A&year=2022&promo=exclude`).
- **Entity Framework Core with SQLite** stores the sales. On first run the app creates `blueshift.db` and imports
  `Problem2.csv` (read with **CsvHelper**), flagging promotions as it goes.
- **Chart.js** draws the chart in the browser from the daily totals the page model works out.
- **xUnit** for tests.

I chose this setup for simplicity:

- **One project and one command.** `dotnet run` starts everything; there's no separate front end, Node build step
  or API to wire up.
- **The logic is in C#.** Filtering, totals and promotion detection all happen on the server, where they're easy to
  read and test. The JavaScript only draws the chart and handles the small bits of interaction.
- **It works without much JavaScript.** Filtering is an ordinary form submit, which keeps the moving parts few.
- **It's enough for the data.** About 16,000 rows and roughly 1,300 days of points is comfortably handled by a
  server-rendered page.

### Drawbacks of this approach

- **Every filter change reloads the page.** The server re-runs the queries and re-renders the HTML each time. It's
  quick at this size, but it's less smooth than a front end that updates in place, and it would feel slow with much
  more data.
- **No API.** The chart data is written straight into the page, so nothing else (another dashboard, a mobile app,
  an export) can reuse it without adding JSON endpoints.
- **Front-end code is harder to grow and test.** The chart and dropdown logic is plain JavaScript inside the Razor
  page, with no types and no tests. Richer interactions (drill-downs, linked charts, zooming) would get awkward
  quickly; at that point a component framework (React, Angular or Blazor) would be a better fit.
- **Chart.js and the fonts come from CDNs**, so the page needs internet access to draw the chart and look right.
- **Promotions are worked out once, at import.** Changing the promotion rule means deleting `blueshift.db` and
  re-importing, because there are no migrations or re-processing step (`EnsureCreated()` only builds the database
  if it doesn't exist).
- **SQLite suits a single-user, read-mostly app** like this one, but not many people writing at once. A shared,
  production version would want a database server such as SQL Server or PostgreSQL.

## Promotion detection

The CSV doesn't say which sales were promotions, so they have to be inferred. Each sale is compared with the
**previous 90 days of the same customer + product**, and flagged as a promotion if either:

1. **Price discount:** its unit price (net sales ÷ volume) is **at least 5% below the regular price**, where the
   regular price is the **75th percentile** of unit prices over those 90 days; or
2. **Volume spike:** its volume is **at least 3 times the median** daily volume over those 90 days.

It never flags returns or credits (zero or negative volume or net sales), and doesn't judge a day until there are at
least 14 earlier sales to compare against. The code is in `Promotions/PromoDetector.cs`, and the thresholds are
together in `PromoDetectionOptions.cs`.

**Why these choices:**

- **Per customer + product.** Unit prices range from about $4.50 to $27.60 across products and differ slightly
  between customers, so each pair needs its own baseline.
- **Both signals.** Most promotions show up as a price drop, but some show up as a volume spike without much price
  change (or a huge first day), so checking either catches more.
- **75th percentile rather than the median.** My first version compared against the median price over 28 days, and
  it missed most of the longer promotions. For example, Customer B's product 43361 was sold at $14.40 instead of its
  usual $17.28 from late February to early April 2022. Once the promotion made up half of the history, the median
  *became* the promotion price and the flags stopped after less than three weeks. Promotions pull prices down, rarely up,
  so the upper part of the price history is a better stand-in for the regular shelf price. With the 75th percentile
  and a 90-day window, the whole six-week promotion is flagged.
- **Earlier days only.** The baseline only uses sales before the day being judged, the way it would have to work if
  it were flagging promotions as they happen.
- **Worked out once, at import,** and stored in `Sale.IsPromo`, so the page can filter with a simple `WHERE`.

**Result:** 3,016 of 16,221 rows (18.6%) are flagged. They account for **about 50% of all volume**, and their
average price is $7.56 a unit against $11.14 for everything else. Half of volume on promotion is realistic for
consumer goods, and it shows why being able to hide or isolate promotions matters.

**Limitations:**

- A **permanent price cut** is flagged as a promotion until it fills most of the 90-day window.
- A **non-promotional spike** (e.g. a retailer stocking up) is flagged too.
- The **first couple of weeks** of each customer + product aren't judged, for lack of history.
- The **thresholds are judgement calls** tuned on this data; with a real promotion calendar I'd measure accuracy
  and tune from that.
- With **"Promotions only"** selected, days without any promotion are simply missing, so the line joins across the
  gaps. The table view shows the individual days.

## Data and assumptions

- **16,221 rows**: 2 customers, 10 products, daily from 1 January 2020 to 30 June 2023, with at most one row per
  customer, product and day.
- **Returns and adjustments are kept.** 14 rows have zero or negative volume (e.g. -14,318 units for Customer A,
  product 41200, in March 2020), and one has positive volume but negative net sales. They're real and count towards
  totals, but they're excluded from promotion detection because their unit price is meaningless.
- **Product codes are stored as text.** They look like numbers but they're identifiers, not quantities.
- **Some products start part-way through:** 52500 in November 2020, 52710 in March 2021, 53044 in March 2022, and
  53460 only in April 2023 (71 days of sales).
- **Currency is assumed to be Australian dollars.** The CSV doesn't say; it only affects the `$` shown on screen.
- **Volume is in units** and net sales are taken as the total for the day, so unit price = net sales ÷ volume.

## Choices beyond the brief

The brief asks for a date/volume graph, filters for customers, products and years, and a way to hide or only show
promotional sales. I kept the extras small:

- **Customer and product filters allow several selections**, since the brief refers to them in the plural. Year is
  a single choice, which together with "All years" covers the requirement simply.
- **A table view** alongside the chart, showing each day's volume, net sales and price per unit. It's useful for
  checking numbers and for anyone who can't use the chart.
- **Headline figures** for the current selection: total volume, net sales, average price per unit and trading days.
- **Bars or a line.** The chart uses bars when 120 days or fewer are shown and a line for longer periods, where bars
  would be too thin to read.
- **The selection is kept in the URL**, so a filtered view can be bookmarked or shared and survives a refresh.
- **Dark mode and small screens** are supported.

I also tried a date range filter and a financial year/quarter view with period-on-period changes, but took them out
to keep the code simple and focused on the brief. They're listed below as improvements.

## Potential Improvements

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
