# MB_Kur_graph

A production-ready C# console application that fetches historical forex exchange rates from the Turkish Central Bank (TCMB), exports data to CSV, and generates visualization charts.

## Features

- ✅ **Fetch from TCMB API** – Retrieves daily buying and selling rates for any currency
- ✅ **CSV Export** – Structured data export with Date, Buying, Selling columns
- ✅ **PNG Charts** – Visual representation of exchange rate trends
- ✅ **Monthly Analytics** – Calculates month-over-month percentage changes
- ✅ **Flexible Date Input** – Supports both full dates (yyyy-MM-dd) and month shorthand (yyyy-MM)
- ✅ **Timestamped Output** – Automatic unique filenames with execution timestamps
- ✅ **Error Handling** – Gracefully handles missing days and network issues

## Prerequisites

- **.NET 10.0** or later
- **ScottPlot 5.1.58** (included in project dependencies)

## Installation

1. Clone the repository:
```bash
git clone https://github.com/tezkere/MB_Kur_graph.git
cd MB_Kur_graph/MB_Kur_graph
```

2. Restore dependencies:
```bash
dotnet restore
```

3. Build the project:
```bash
dotnet build
```

## Usage

### Basic Syntax

```bash
dotnet run -- <CURRENCY> <START_DATE> [END_DATE]
```

### Arguments

- `CURRENCY` – ISO 4217 currency code (e.g., USD, EUR, GBP, TRY)
- `START_DATE` – Start date in `yyyy-MM` or `yyyy-MM-dd` format
- `END_DATE` – (Optional) End date in `yyyy-MM` or `yyyy-MM-dd` format

### Examples

**Fetch entire month (April 2026):**
```bash
dotnet run -- USD 2026-04
```
Output:
- CSV: `output/20260504_143022_USD_20260401_20260430.csv`
- PNG: `output/20260504_143022_USD_20260401_20260430.png`

**Fetch multiple months (March – April 2026):**
```bash
dotnet run -- EUR 2026-03 2026-04
```

**Fetch specific date range:**
```bash
dotnet run -- TRY 2026-04-15 2026-04-30
```

**Fetch single day:**
```bash
dotnet run -- GBP 2026-05-01
```

## Output Files

All output is saved in the `output/` folder with automatic timestamping:

### Format
```
{timestamp}_{currency}_{startDate}_{endDate}.{extension}
```

**Example:** `20260504_143022_USD_20260401_20260430.csv`
- `20260504_143022` – Execution timestamp (May 4, 2026 @ 14:30:22)
- `USD` – Currency code
- `20260401` – Start date (April 1)
- `20260430` – End date (April 30)

### CSV Format
```
Date,Buying,Selling
2026-04-01,44.3938,44.4738
2026-04-02,44.4155,44.4955
...
```

### PNG Format
- 1200x600 resolution
- Dual line chart (Buying/Selling rates)
- Date labels on X-axis
- Legend and axis labels

## Console Output

The application provides real-time feedback:

```
Fetching USD from 2026-04-01 to 2026-04-30...
Fetched 21 daily records.
✓ CSV: output/20260504_143022_USD_20260401_20260430.csv

Monthly percent changes:
  2026-04: Buy +0.5234% | Sell +0.5234%

✓ PNG: output/20260504_143022_USD_20260401_20260430.png
```

## Project Structure

```
MB_Kur_graph/
├── Program.cs          # Main orchestration and chart generation
├── KurUtils.cs         # API fetching, parsing, and data operations
├── MB_Kur_graph.csproj # Project configuration and dependencies
└── output/             # Generated CSV and PNG files (auto-created)
```

## Key Components

### Program.cs
- CLI argument parsing (supports flexible date formats)
- Orchestrates data fetching, export, and charting
- Generates timestamped output filenames
- Displays monthly analytics

### KurUtils.cs
- `FetchRates()` – Async day-by-day API calls to TCMB
- `ParseDateOrMonth()` – Flexible date format parsing
- `GetMonthEnd()` – Month boundary calculation
- `ExportCsv()` – CSV file generation
- `CalculateMonthlyChange()` – Month-over-month analysis

## API Details

### TCMB API
- **Endpoint:** `https://www.tcmb.gov.tr/kurlar/{yyyyMM}/{ddMMyyyy}.xml`
- **Format:** XML with Currency nodes containing ForexBuying/ForexSelling elements
- **Coverage:** Business days only (weekends and holidays excluded)
- **Timeout:** 15 seconds per request

### Data Handling
- **Decimal Parsing:** Culture-invariant (handles Turkish decimal comma → period conversion)
- **Missing Days:** Silently skipped (API returns 404 for weekends/holidays)
- **Date Range:** Full month from start to end (inclusive)

## Error Handling

The application handles:
- ✓ Invalid date formats
- ✓ Network timeouts
- ✓ Malformed XML responses
- ✓ Missing currency data
- ✓ Date validation (end before start)

## Performance

- **Typical Run:** 5-15 seconds for a full month
- **Network I/O:** ~20-30 HTTP requests per month (only business days)
- **Memory:** <50 MB for typical queries

## Development

### Build
```bash
dotnet build
```

### Run
```bash
cd MB_Kur_graph
dotnet run -- USD 2026-04
```

### Clean
```bash
dotnet clean
rm -rf output/
```

## License

This project is public and available for general use.

## Author

Created as a production-quality exchange rate analysis tool.

## Support

For issues or contributions, please use the repository's issue tracker.
