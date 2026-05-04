using ScottPlot;

class Program
{
	static async Task<int> Main(string[] args)
	{
		if (args.Length < 2)
		{
			Console.WriteLine("Usage: MB_Kur_graph <CURRENCY> <START(yyyy-MM or yyyy-MM-dd)> [END(yyyy-MM or yyyy-MM-dd)]");
			return 1;
		}

		string currency = args[0];

		DateTime start;
		DateTime end;
		try
		{
			start = KurUtils.ParseDateOrMonth(args[1]);
			bool startIsMonth = KurUtils.IsMonth(args[1]); // Check if input was yyyy-MM format

			if (args.Length >= 3)
			{
				end = KurUtils.ParseDateOrMonth(args[2]);
				bool endIsMonth = KurUtils.IsMonth(args[2]); // Check if end input was yyyy-MM format
				
				// If end date is in yyyy-MM format, extend to the last day of that month
				if (endIsMonth)
					end = KurUtils.GetMonthEnd(end);
			}
			else
			{
				// If user passed only a month (yyyy-MM), treat as that full month
				if (startIsMonth)
					end = KurUtils.GetMonthEnd(start);
				else
					end = start;
			}
			
			// Also extend start date if it's a month format
			if (startIsMonth && args.Length >= 3)
			{
				// start already points to first day, no change needed
			}
		}
		catch (FormatException fe)
		{
			Console.WriteLine(fe.Message);
			return 2;
		}

		if (end < start)
		{
			Console.WriteLine("End date is before start date.");
			return 3;
		}

		Console.WriteLine($"Fetching {currency} from {start:yyyy-MM-dd} to {end:yyyy-MM-dd}...");
		var data = await KurUtils.FetchRates(currency, start, end);
		Console.WriteLine($"Fetched {data.Count} daily records.");

		if (data.Count == 0)
		{
			Console.WriteLine("No data retrieved. Exiting.");
			return 0;
		}

		// Ensure output folder exists
		if (!Directory.Exists("output"))
			Directory.CreateDirectory("output");

		// Generate filename with timestamp at the beginning
		string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
		string csvName = Path.Combine("output", $"{timestamp}_{currency}_{start:yyyyMMdd}_{end:yyyyMMdd}.csv");
		KurUtils.ExportCsv(data, csvName);
		Console.WriteLine($"CSV written: {csvName}");

		var monthly = KurUtils.CalculateMonthlyChange(data);
		if (monthly.Count > 0)
		{
			Console.WriteLine("Monthly percent changes (month, buy%, sell%):");
			foreach (var kvp in monthly.OrderBy(k => k.Key))
			{
				Console.WriteLine($"{kvp.Key}: {kvp.Value.buyPercent:F4}% , {kvp.Value.sellPercent:F4}%");
			}
		}

		// Generate chart PNG
		try
		{
			string pngName = Path.Combine("output", $"{timestamp}_{currency}_{start:yyyyMMdd}_{end:yyyyMMdd}.png");
			CreateChart(data, currency, pngName);
			Console.WriteLine($"PNG chart written: {pngName}");
		}
		catch (Exception ex)
		{
			Console.WriteLine($"Chart generation failed: {ex.Message}");
		}

		return 0;
	}

	static void CreateChart(List<(DateTime date, double buy, double sell)> data, string currency, string outPath)
	{
		var plt = new Plot();

		// Prepare data: xs as sequential indices, dates for labels
		var xs = Enumerable.Range(0, data.Count).Select(i => (double)i).ToArray();
		var buys = data.Select(d => d.buy).ToArray();
		var sells = data.Select(d => d.sell).ToArray();
		var dates = data.Select(d => d.date).ToArray();

		// Add scatter lines (without label parameter, will set via plottable)
		var buyScatter = plt.Add.Scatter(xs, buys);
		buyScatter.LegendText = "Buying";
		
		var sellScatter = plt.Add.Scatter(xs, sells);
		sellScatter.LegendText = "Selling";

		// Set title and labels
		plt.Title($"{currency} - Daily Forex Rates ({data.First().date:yyyy-MM-dd} to {data.Last().date:yyyy-MM-dd})");
		plt.XLabel("Date");
		plt.YLabel("Exchange Rate");

		// Set custom X-axis tick labels (every Nth date to avoid crowding)
		int step = Math.Max(1, data.Count / 10); // Show ~10 labels
		var tickPositions = new List<double>();
		var tickLabels = new List<string>();
		for (int i = 0; i < data.Count; i += step)
		{
			tickPositions.Add(i);
			tickLabels.Add(dates[i].ToString("yyyy-MM-dd"));
		}
		plt.Axes.Bottom.SetTicks(tickPositions.ToArray(), tickLabels.ToArray());

		// Show legend
		plt.ShowLegend();

		// Render and save as PNG
		plt.SavePng(outPath, 1200, 600);
	}
}
