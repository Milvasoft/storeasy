namespace Storeasy.Domain.Analytics;

/// <summary>
/// Shared rules of the store page metrics.
/// </summary>
public static class StoreMetricRules
{
    /// <summary>
    /// <see cref="StoreMetric.Country"/> of a row that is not split by country (the total of every country).
    /// </summary>
    public const string AllCountries = "";

    /// <summary>
    /// Country code used when the store does not name the country of an event.
    /// </summary>
    public const string UnknownCountry = "ZZ";

    /// <summary>
    /// Column length of <see cref="StoreMetric.Country"/>.
    /// </summary>
    public const int CountryMaxLength = 8;

    /// <summary>
    /// Longest date range one query reads, in days.
    /// </summary>
    public const int MaxRangeDays = 400;

    /// <summary>
    /// Months of daily rows kept; <c>storeMetric_cleanup.sql</c> deletes older ones.
    /// </summary>
    public const int RetentionMonths = 25;

    /// <summary>
    /// Months of Google Play report files read the first time a record is synced (the current month included).
    /// </summary>
    public const int PlayBackfillMonths = 6;

    /// <summary>
    /// Days the Microsoft Store analytics API is read back the first time a record is synced.
    /// </summary>
    public const int MicrosoftBackfillDays = 90;

    /// <summary>
    /// Days read again on every later sync, because the stores complete and correct recent days late.
    /// </summary>
    public const int RefreshDays = 7;

    /// <summary>
    /// Days after its end a month counts as closed: the stores have published and corrected all of it by then.
    /// </summary>
    public const int MonthClosedAfterDays = 10;

    /// <summary>
    /// Months in a row without a Google Play file after which the app's history is taken to have started.
    /// </summary>
    public const int PlayHistoryGapMonths = 12;

    /// <summary>
    /// Years in a row without an App Store report after which the account's history is taken to have started.
    /// </summary>
    public const int AppleHistoryGapYears = 3;

    /// <summary>
    /// First day the Microsoft Store reports daily acquisitions for.
    /// </summary>
    public static readonly DateOnly MicrosoftHistoryStart = new(2016, 10, 1);

    /// <summary>
    /// Last day of the newest closed month (<see cref="MonthClosedAfterDays"/>).
    /// </summary>
    /// <param name="today"></param>
    /// <returns></returns>
    public static DateOnly ClosedThrough(DateOnly today)
    {
        var reference = today.AddDays(-MonthClosedAfterDays);

        return new DateOnly(reference.Year, reference.Month, 1).AddDays(-1);
    }

    /// <summary>
    /// Normalizes a store's country or territory code: upper case, trimmed, <see cref="UnknownCountry"/> when empty or too long.
    /// </summary>
    /// <param name="country"></param>
    /// <returns></returns>
    public static string NormalizeCountry(string country)
    {
        var value = country?.Trim().ToUpperInvariant();

        return string.IsNullOrEmpty(value) || value.Length > CountryMaxLength ? UnknownCountry : value;
    }

    /// <summary>
    /// Normalizes the country of a stored row: empty (or null) stays <see cref="AllCountries"/>, anything else goes
    /// through <see cref="NormalizeCountry"/>.
    /// </summary>
    /// <param name="country"></param>
    /// <returns></returns>
    public static string NormalizeSlice(string country) => string.IsNullOrEmpty(country) ? AllCountries : NormalizeCountry(country);

    /// <summary>
    /// Downloads divided by page views, or null when there were no page views.
    /// </summary>
    /// <param name="downloads">Downloads counted where page views are known.</param>
    /// <param name="pageViews"></param>
    /// <returns></returns>
    public static double? ConversionRate(long? downloads, long? pageViews)
        => pageViews is > 0 && downloads.HasValue ? Math.Round((double)downloads.Value / pageViews.Value, 6) : null;

    /// <summary>
    /// Change from <paramref name="previous"/> to <paramref name="current"/> as a fraction (0.25 is 25 percent more), or
    /// null when there is nothing to compare with.
    /// </summary>
    /// <param name="current"></param>
    /// <param name="previous"></param>
    /// <returns></returns>
    public static double? Change(double? current, double? previous)
        => current.HasValue && previous is > 0 ? Math.Round((current.Value - previous.Value) / previous.Value, 6) : null;
}
