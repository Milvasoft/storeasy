using System.Text.RegularExpressions;

namespace Storeasy.Application.Utils.Revenue;

/// <summary>
/// Rules of the revenue data: vendor numbers, reporting currencies, periods and changes.
/// </summary>
public static partial class RevenueRules
{
    /// <summary>
    /// Days of App Store daily reports read the first time.
    /// </summary>
    public const int AppleBackfillDays = 90;

    /// <summary>
    /// Days of App Store daily reports read again on later runs (Apple completes reports late).
    /// </summary>
    public const int AppleRefreshDays = 7;

    /// <summary>
    /// Latest days asked for subscription reports while an account has none: the rest is read once one of them has a report.
    /// </summary>
    public const int SubscriptionProbeDays = 7;

    /// <summary>
    /// Monthly Play files read the first time.
    /// </summary>
    public const int PlayBackfillMonths = 3;

    /// <summary>
    /// Longest dashboard period.
    /// </summary>
    public const int MaxPeriodDays = 366;

    [GeneratedRegex(@"^\d{5,12}$")]
    private static partial Regex VendorNumberPattern();

    /// <summary>
    /// The vendor number as stored (digits only), an empty string to clear it, or null when it is not one.
    /// </summary>
    public static string NormalizeVendorNumber(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var trimmed = value.Trim();

        return VendorNumberPattern().IsMatch(trimmed) ? trimmed : null;
    }

    /// <summary>
    /// Whether <paramref name="currency"/> is a reporting currency.
    /// </summary>
    public static bool IsReportingCurrency(string currency) => currency != null && ExchangeRates.ReportingCurrencies.Contains(currency);

    /// <summary>
    /// First day of subscription reports to read again: a week before the last day asked for, at most the backfill.
    /// </summary>
    public static DateOnly SubscriptionFrom(DateOnly today, DateOnly readThrough)
    {
        var from = readThrough.AddDays(-AppleRefreshDays);
        var first = today.AddDays(-AppleBackfillDays);

        return from < first ? first : from;
    }

    /// <summary>
    /// The change of <paramref name="current"/> against <paramref name="previous"/> as a fraction; null without a base.
    /// </summary>
    public static double? Change(decimal? current, decimal? previous)
        => current.HasValue && previous is decimal p && p != 0 ? (double)((current.Value - p) / Math.Abs(p)) : null;

    /// <summary>
    /// The change of a count.
    /// </summary>
    public static double? Change(long? current, long? previous) => Change((decimal?)current, (decimal?)previous);

    /// <summary>
    /// The period asked for: <paramref name="from"/> to <paramref name="to"/>, or the last <paramref name="days"/> days
    /// ending yesterday; and the previous period of the same length.
    /// </summary>
    public static (DateOnly From, DateOnly To, DateOnly PreviousFrom, DateOnly PreviousTo) Period(DateOnly today, DateOnly? from, DateOnly? to, int? days)
    {
        var end = to ?? today.AddDays(-1);
        var start = from ?? end.AddDays(1 - Math.Clamp(days ?? 30, 1, MaxPeriodDays));

        if (start > end)
            (start, end) = (end, start);

        if (end.DayNumber - start.DayNumber + 1 > MaxPeriodDays)
            start = end.AddDays(1 - MaxPeriodDays);

        var length = end.DayNumber - start.DayNumber + 1;

        return (start, end, start.AddDays(-length), start.AddDays(-1));
    }
}
