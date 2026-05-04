using ScottPlot;

/// <summary>
/// Fetches historical forex exchange rates from Turkish Central Bank (TCMB) API,
/// exports data to CSV, and generates a visualization chart in PNG format.
/// </summary>
class Program
{
	static async Task<int> Main(string[] args)
	{
		if (args.Length < 2)
		{
			Console.WriteLine("Usage: MB_Kur_graph <CURRENCY> <START(yyyy-MM or yyyy-MM-dd)> [END(yyyy-MM or yyyy-MM-dd)]");
			Console.WriteLine("Example: dotnet run -- USD 2026-04        (entire month)");
			Console.WriteLine("Example: dotnet run -- EUR 2026-03 2026-04 (two months)");
			return 1;
		}

		string currency = args[0];
		DateTime start, end;

		try
		{
			start = KurUtils.ParseDateOrMonth(args[1]);
			bool startIsMonth = KurUtils.IsMonth(args[1]);

			if (args.Length >= 3)
			{
				end = KurUtils.ParseDateOrMonth(args[2]);
				bool endIsMonth = KurUtils.IsMonth(args[2]);
				if (endIsMonth)
					end = KurUtils.GetMonthEnd(end);
			}
			else
			{
				end = startIsMonth ? KurUtils.GetMonthEnd(start) : start;
			}
		}
		catch (FormatException fe)
		{
			Console.WriteLine($"Error: {fe.Message}");
			return 2;
		}

		if (end < start)
		{
			Console.WriteLine("Error: End date is before start date.");
			return 3;
		}

		Console.WriteLine($"Fetching {currency} from {start:yyyy-MM-dd} to {end:yyyy-MM-dd}...");
		var data = await KurUtils.FetchRates(currency, start, end);
		Console.WriteLine($"Fetched {data.Count} daily records.");

		if (data.Count == 0)
		{
			Console.WriteLine("No data retrieved.");
			return 0;
		}

		if (!Directory.Exists("output"))
			Directory.CreateDirectory("output");

		string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
		string basename = $"{timestamp}_{currency}_{start:yyyyMMdd}_{end:yyyyMMdd}";
		string csvPath = Path.Combine("output", $"{basename}.csv");
		string pngPath = Path.Combine("output", $"{basename}.png");

		KurUtils.ExportCsv(data, csvPath);
		Console.WriteLine($"✓ CSV: {csvPath}");

		var monthly = KurUtils.CalculateMonthlyChange(data);
		if (monthly.Count > 0)
		{
			Console.WriteLine("\nMonthly percent changes:");
			foreach (var (month, (buyPct, sellPct)) in monthly.OrderBy(k => k.Key))
				Console.WriteLine($"  {month}: Buy {buyPct:+0.0000;-0.0000;0.0000}% | Sell {sellPct:+0.0000;-0.0000;0.0000}%");
		}

		try
		{
			CreateChart(data, currency, pngPath);
			Console.WriteLine($"✓ PNG: {pngPath}");
		}
		catch (Exception ex)
		{
			Console.WriteLine($"✗ Chart generation failed: {ex.Message}");
		}

		return 0;
	}

	/// <summary>
	/// Creates and saves a chart showing daily buying and selling rates.
	/// </summary>
	static void CreateChart(List<(DateTime date, double buy, double sell)> data, string currency, string outPath)
	{
		var plt = new Plot();

		var xs = Enumerable.Range(0, data.Count).Select(i => (double)i).ToArray();
		var buys = data.Select(d => d.buy).ToArray();
		var sells = data.Select(d => d.sell).ToArray();
		var dates = data.Select(d => d.date).ToArray();

		var buyScatter = plt.Add.Scatter(xs, buys);
		buyScatter.LegendText = "Buying";

		var sellScatter = plt.Add.Scatter(xs, sells);
		sellScatter.LegendText = "Selling";

		plt.Title($"{currency} Exchange Rate");
		plt.XLabel("Date");
		plt.YLabel("Rate");

		int step = Math.Max(1, data.Count / 10);
		var tickPositions = new List<double>();
		var tickLabels = new List<string>();
		for (int i = 0; i < data.Count; i += step)
		{
			tickPositions.Add(i);
			tickLabels.Add(dates[i].ToString("MM-dd"));
		}
		plt.Axes.Bottom.SetTicks(tickPositions.ToArray(), tickLabels.ToArray());

		plt.ShowLegend();
		plt.SavePng(outPath, 1200, 600);
	}
}
