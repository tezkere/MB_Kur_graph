using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

static class KurUtils
{
    private static readonly HttpClient HttpClient = new HttpClient() { Timeout = TimeSpan.FromSeconds(15) };

    public static bool IsMonth(string s)
    {
        // Check if the string is in yyyy-MM format (not a full yyyy-MM-dd date)
        return DateTime.TryParseExact(s, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }

    public static DateTime ParseDateOrMonth(string s)
    {
        if (DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d;
        if (DateTime.TryParseExact(s, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var m))
            return new DateTime(m.Year, m.Month, 1);
        throw new FormatException($"Invalid date format: {s}. Use yyyy-MM or yyyy-MM-dd");
    }

    public static DateTime GetMonthEnd(DateTime date) => new DateTime(date.Year, date.Month, DateTime.DaysInMonth(date.Year, date.Month));

    public static async Task<List<(DateTime date, double buy, double sell)>> FetchRates(string currency, DateTime start, DateTime end)
    {
        var list = new List<(DateTime, double, double)>();

        for (var date = start; date <= end; date = date.AddDays(1))
        {
            string url = $"https://www.tcmb.gov.tr/kurlar/{date:yyyyMM}/{date:ddMMyyyy}.xml";
            try
            {
                using var resp = await HttpClient.GetAsync(url);
                if (!resp.IsSuccessStatusCode)
                    continue;

                string xml = await resp.Content.ReadAsStringAsync();
                XDocument doc = XDocument.Parse(xml);

                var node = doc.Descendants("Currency")
                    .FirstOrDefault(x => string.Equals((string?)x.Attribute("CurrencyCode"), currency, StringComparison.OrdinalIgnoreCase));

                if (node == null)
                    continue;

                string? buyRaw = node.Element("ForexBuying")?.Value?.Trim();
                string? sellRaw = node.Element("ForexSelling")?.Value?.Trim();
                if (string.IsNullOrWhiteSpace(buyRaw) || string.IsNullOrWhiteSpace(sellRaw))
                    continue;

                buyRaw = buyRaw.Replace(',', '.');
                sellRaw = sellRaw.Replace(',', '.');

                if (double.TryParse(buyRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var buy) &&
                    double.TryParse(sellRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var sell))
                {
                    list.Add((date, buy, sell));
                }
            }
            catch (HttpRequestException)
            {
                // skip
            }
            catch (XmlException)
            {
                // skip
            }
        }

        return list;
    }

    public static void ExportCsv(List<(DateTime date, double buy, double sell)> data, string path)
    {
        var lines = new List<string> { "Date,Buying,Selling" };
        foreach (var (date, buy, sell) in data)
            lines.Add($"{date:yyyy-MM-dd},{buy.ToString("G", CultureInfo.InvariantCulture)},{sell.ToString("G", CultureInfo.InvariantCulture)}");
        File.WriteAllLines(path, lines);
    }

    public static Dictionary<string, (double buyPercent, double sellPercent)> CalculateMonthlyChange(List<(DateTime date, double buy, double sell)> data)
    {
        var result = new Dictionary<string, (double, double)>();
        if (data.Count == 0)
            return result;

        var monthlyLast = data
            .GroupBy(x => new { x.date.Year, x.date.Month })
            .ToDictionary(g => new DateTime(g.Key.Year, g.Key.Month, 1), g => g.OrderBy(x => x.date).Last());

        var months = monthlyLast.Keys.OrderBy(d => d).ToList();
        for (int i = 1; i < months.Count; i++)
        {
            var prev = monthlyLast[months[i - 1]];
            var curr = monthlyLast[months[i]];
            double buyPct = prev.buy == 0 ? 0 : ((curr.buy - prev.buy) / prev.buy) * 100.0;
            double sellPct = prev.sell == 0 ? 0 : ((curr.sell - prev.sell) / prev.sell) * 100.0;
            result[months[i].ToString("yyyy-MM")] = (buyPct, sellPct);
        }

        return result;
    }
}
