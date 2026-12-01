using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Domain.Analytics;

namespace Storeasy.Application.Utils.Revenue;

/// <summary>
/// Builds the revenue report and RevenueCat figures from stored rows (pure, unit tested): every amount is converted to the
/// reporting currency on its own day; a currency without a rate is left out and named.
/// </summary>
public static class RevenueReports
{
    /// <summary>
    /// The report of a period and its previous period.
    /// </summary>
    public static RevenueReportDto Build(IEnumerable<RevenueDay> rows,
                                         ExchangeRates rates,
                                         string currency,
                                         DateOnly from,
                                         DateOnly to,
                                         DateOnly previousFrom,
                                         DateOnly previousTo,
                                         IReadOnlyDictionary<int, string> appNames)
    {
        var unconverted = new SortedSet<string>(StringComparer.Ordinal);
        var converted = rows.Select(r =>
        {
            var proceeds = rates.Convert(r.ProceedsAmount, r.ProceedsCurrency, currency, r.Date);
            var sales = rates.Convert(r.CustomerAmount, r.CustomerCurrency, currency, r.Date);

            if (proceeds == null && r.ProceedsCurrency != null)
                unconverted.Add(r.ProceedsCurrency);

            if (sales == null && r.CustomerCurrency != null)
                unconverted.Add(r.CustomerCurrency);

            return (Row: r, Proceeds: proceeds ?? 0, Sales: sales ?? 0);
        }).ToList();
        var current = converted.Where(c => c.Row.Date >= from && c.Row.Date <= to).ToList();
        var previous = converted.Where(c => c.Row.Date >= previousFrom && c.Row.Date <= previousTo).ToList();
        var proceedsNow = current.Sum(c => c.Proceeds);
        var proceedsBefore = previous.Sum(c => c.Proceeds);

        return new RevenueReportDto
        {
            From = from,
            To = to,
            Currency = currency,
            Proceeds = Round(proceedsNow),
            PreviousProceeds = Round(proceedsBefore),
            ProceedsChange = RevenueRules.Change(proceedsNow, previous.Count == 0 ? null : proceedsBefore),
            Sales = Round(current.Sum(c => c.Sales)),
            Units = current.Sum(c => c.Row.Units),
            Estimated = current.Any(c => c.Row.Estimated),
            Unconverted = [.. unconverted],
            Daily = [.. Enumerable.Range(0, to.DayNumber - from.DayNumber + 1).Select(i => from.AddDays(i)).Select(day =>
            {
                var rowsOfDay = current.Where(c => c.Row.Date == day).ToList();

                return new RevenueDayDto
                {
                    Date = day,
                    Proceeds = Round(rowsOfDay.Sum(c => c.Proceeds)),
                    Sales = Round(rowsOfDay.Sum(c => c.Sales)),
                    Units = rowsOfDay.Sum(c => c.Row.Units),
                    ByApp = rowsOfDay.GroupBy(c => c.Row.AppId ?? 0).ToDictionary(g => g.Key, g => Round(g.Sum(c => c.Proceeds))),
                };
            })],
            ByCountry = Slices(current, c => c.Row.Country ?? "ZZ", null),
            ByProductType = Slices(current, c => c.Row.ProductType.ToString(), null),
            ByStore = Slices(current, c => c.Row.Store.ToString(), null),
            ByApp = Slices(current, c => (c.Row.AppId ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture), key => appNames.TryGetValue(int.Parse(key, System.Globalization.CultureInfo.InvariantCulture), out var name) ? name : null),
            PreviousByApp = Slices(previous, c => (c.Row.AppId ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture), null),
            PreviousUnits = previous.Sum(c => c.Row.Units),
        };
    }

    /// <summary>
    /// RevenueCat figures per app: the latest overview read by the day after the period (the overview is read "now", the
    /// period ends yesterday) and the chart revenue of the period,
    /// converted to <paramref name="currency"/>.
    /// </summary>
    public static Dictionary<int, RevenueCatFiguresDto> RevenueCat(IEnumerable<RevenueCatSnapshot> snapshots, ExchangeRates rates, string currency, DateOnly from, DateOnly to)
        => snapshots.GroupBy(s => s.AppId).ToDictionary(g => g.Key, g =>
        {
            var overview = g.Where(s => s.HasOverview).OrderByDescending(s => s.Date).FirstOrDefault();
            var period = g.Where(s => s.Date >= from && s.Date <= to && s.Revenue.HasValue).ToList();

            return new RevenueCatFiguresDto
            {
                Date = overview?.Date,
                Mrr = Convert(rates, overview?.Mrr, overview?.Currency, currency, overview?.Date ?? to),
                Revenue28Days = Convert(rates, overview?.Revenue28Days, overview?.Currency, currency, overview?.Date ?? to),
                PeriodRevenue = period.Count == 0 ? null : Round(period.Sum(s => rates.Convert(s.Revenue.Value, s.Currency, currency, s.Date) ?? 0)),
                ActiveSubscriptions = overview?.ActiveSubscriptions,
                ActiveTrials = overview?.ActiveTrials,
                NewCustomers = overview?.NewCustomers,
            };
        });

    /// <summary>
    /// The sum of several apps' RevenueCat figures.
    /// </summary>
    public static RevenueCatFiguresDto Sum(IEnumerable<RevenueCatFiguresDto> figures)
    {
        var list = figures.ToList();

        return new RevenueCatFiguresDto
        {
            Date = list.Select(f => f.Date).Where(d => d.HasValue).DefaultIfEmpty(null).Max(),
            Mrr = SumOf(list.Select(f => f.Mrr)),
            Revenue28Days = SumOf(list.Select(f => f.Revenue28Days)),
            PeriodRevenue = SumOf(list.Select(f => f.PeriodRevenue)),
            ActiveSubscriptions = (long?)SumOf(list.Select(f => (decimal?)f.ActiveSubscriptions)),
            ActiveTrials = (long?)SumOf(list.Select(f => (decimal?)f.ActiveTrials)),
            NewCustomers = (long?)SumOf(list.Select(f => (decimal?)f.NewCustomers)),
        };
    }

    private static decimal? SumOf(IEnumerable<decimal?> values)
    {
        var present = values.Where(v => v.HasValue).ToList();

        return present.Count == 0 ? null : present.Sum();
    }

    private static decimal? Convert(ExchangeRates rates, decimal? amount, string from, string to, DateOnly day)
        => amount is decimal value && rates.Convert(value, from, to, day) is decimal converted ? Round(converted) : null;

    private static List<RevenueSliceDto> Slices(IEnumerable<(RevenueDay Row, decimal Proceeds, decimal Sales)> rows, Func<(RevenueDay Row, decimal Proceeds, decimal Sales), string> key, Func<string, string> label)
        => [.. rows.GroupBy(key)
                   .Select(g => new RevenueSliceDto { Key = g.Key, Label = label?.Invoke(g.Key), Proceeds = Round(g.Sum(c => c.Proceeds)), Sales = Round(g.Sum(c => c.Sales)), Units = g.Sum(c => c.Row.Units) })
                   .OrderByDescending(s => s.Proceeds)];

    private static decimal Round(decimal value) => Math.Round(value, 2);
}
