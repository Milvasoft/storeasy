using System.Globalization;
using System.Xml.Linq;

namespace Storeasy.Application.Utils.Revenue;

/// <summary>
/// One ECB reference rate.
/// </summary>
/// <param name="Date">Rate day.</param>
/// <param name="Currency">Currency.</param>
/// <param name="PerEuro">Units of the currency per euro.</param>
public sealed record EuroRate(DateOnly Date, string Currency, decimal PerEuro);

/// <summary>
/// The euro foreign exchange reference rates of the European Central Bank
/// (<c>https://www.ecb.europa.eu/stats/eurofxref/eurofxref-hist-90d.xml</c>: <c>Cube time="YYYY-MM-DD"</c> with one
/// <c>Cube currency="USD" rate="1.0894"</c> per currency, units per euro), and conversions between any two of their
/// currencies on a day, using the latest rate day at or before it (no rates on weekends and TARGET holidays).
/// </summary>
public sealed class ExchangeRates
{
    /// <summary>
    /// Days a rate is looked back for.
    /// </summary>
    public const int LookBackDays = 10;

    /// <summary>
    /// Currencies an organization can report in (euro and ECB reference currencies people ask for most).
    /// </summary>
    public static readonly IReadOnlyList<string> ReportingCurrencies = ["USD", "EUR", "TRY", "GBP", "JPY", "CHF", "CAD", "AUD", "SEK", "NOK", "DKK", "PLN", "CZK", "HUF", "BRL", "INR", "KRW", "MXN", "CNY", "ZAR"];

    private readonly Dictionary<DateOnly, Dictionary<string, decimal>> _byDay;
    private readonly List<DateOnly> _days;

    /// <summary>
    /// Rates from a list.
    /// </summary>
    public ExchangeRates(IEnumerable<EuroRate> rates)
    {
        _byDay = rates.GroupBy(r => r.Date).ToDictionary(g => g.Key, g => g.GroupBy(r => r.Currency).ToDictionary(c => c.Key, c => c.First().PerEuro, StringComparer.Ordinal));
        _days = [.. _byDay.Keys.Order()];
    }

    /// <summary>
    /// Parses the ECB XML.
    /// </summary>
    public static List<EuroRate> Parse(string xml)
    {
        var document = XDocument.Parse(xml);
        var rates = new List<EuroRate>();

        foreach (var day in document.Descendants().Where(e => e.Name.LocalName == "Cube" && e.Attribute("time") != null))
        {
            if (!DateOnly.TryParseExact(day.Attribute("time")!.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                continue;

            foreach (var rate in day.Elements().Where(e => e.Name.LocalName == "Cube"))
            {
                if (rate.Attribute("currency")?.Value is string currency && decimal.TryParse(rate.Attribute("rate")?.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value > 0)
                    rates.Add(new EuroRate(date, currency.ToUpperInvariant(), value));
            }
        }

        return rates;
    }

    /// <summary>
    /// <paramref name="amount"/> of <paramref name="from"/> in <paramref name="to"/> on <paramref name="day"/>; null when a
    /// rate is missing.
    /// </summary>
    public decimal? Convert(decimal amount, string from, string to, DateOnly day)
    {
        if (amount == 0 || string.Equals(from, to, StringComparison.Ordinal))
            return amount;

        var fromRate = Rate(from, day);
        var toRate = Rate(to, day);

        return fromRate is decimal f && toRate is decimal t ? Math.Round(amount / f * t, 4) : null;
    }

    /// <summary>
    /// Whether a currency can be converted at all.
    /// </summary>
    public bool Knows(string currency) => currency == "EUR" || _byDay.Values.Any(d => d.ContainsKey(currency ?? string.Empty));

    private decimal? Rate(string currency, DateOnly day)
    {
        if (currency == "EUR")
            return 1;

        var index = _days.BinarySearch(day);

        index = index >= 0 ? index : ~index - 1;

        for (var i = index; i >= 0 && _days[i] >= day.AddDays(-LookBackDays); i--)
        {
            if (_byDay[_days[i]].TryGetValue(currency ?? string.Empty, out var rate))
                return rate;
        }

        return null;
    }
}
