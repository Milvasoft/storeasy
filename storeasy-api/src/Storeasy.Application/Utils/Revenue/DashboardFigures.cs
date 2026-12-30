using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Content;
using Storeasy.Domain.Eas;
using Storeasy.Domain.Events;
using Storeasy.Domain.Feedback;
using Storeasy.Domain.Registries;
using Storeasy.Domain.Stores;
using System.Globalization;

namespace Storeasy.Application.Utils.Revenue;

/// <summary>
/// Builds the dashboard from rows already read (pure, unit tested).
/// </summary>
public static class DashboardFigures
{
    private static readonly HashSet<string> _released = new(StringComparer.OrdinalIgnoreCase)
    {
        "READY_FOR_SALE", "READY_FOR_DISTRIBUTION", "PROCESSING_FOR_DISTRIBUTION", "PROCESSING_FOR_APP_STORE", "PUBLISHED", "RELEASE", "INSTORE", "COMPLETED",
    };

    /// <summary>
    /// The figures of a period: KPIs with changes, daily revenue and downloads, and one row per app.
    /// </summary>
    public static DashboardDto Build(DateOnly from,
                                     DateOnly to,
                                     DateOnly previousFrom,
                                     DateOnly previousTo,
                                     RevenueReportDto revenue,
                                     IReadOnlyList<App> apps,
                                     IReadOnlyList<StoreMetric> metrics,
                                     IReadOnlyList<StoreReview> reviews,
                                     IReadOnlyList<AppVersionState> versions)
    {
        var current = metrics.Where(m => m.Date >= from && m.Date <= to).ToList();
        var previous = metrics.Where(m => m.Date >= previousFrom && m.Date <= previousTo).ToList();
        var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var previousStart = previousFrom.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var reviewsNow = reviews.Where(r => r.ReviewDate >= start && r.ReviewDate < end).ToList();
        var reviewsBefore = reviews.Where(r => r.ReviewDate >= previousStart && r.ReviewDate < start).ToList();
        var downloadsNow = SumOf(current.Select(m => m.Downloads));
        var downloadsBefore = SumOf(previous.Select(m => m.Downloads));
        var viewsNow = SumOf(current.Select(m => m.PageViews));
        var viewsBefore = SumOf(previous.Select(m => m.PageViews));
        var conversionNow = Rate(downloadsNow, viewsNow);
        var conversionBefore = Rate(downloadsBefore, viewsBefore);
        var ratingNow = Average(reviewsNow);
        var ratingBefore = Average(reviewsBefore);
        var revenueByApp = revenue.ByApp.ToDictionary(s => int.Parse(s.Key, CultureInfo.InvariantCulture), s => s.Proceeds);
        var revenueBeforeByApp = revenue.PreviousByApp.ToDictionary(s => int.Parse(s.Key, CultureInfo.InvariantCulture), s => s.Proceeds);
        var hasPrevious = revenue.PreviousByApp.Count > 0;

        return new DashboardDto
        {
            From = from,
            To = to,
            PreviousFrom = previousFrom,
            PreviousTo = previousTo,
            Currency = revenue.Currency,
            Revenue = Figure(revenue.Proceeds, hasPrevious ? revenue.PreviousProceeds : null),
            Units = Figure(revenue.Units, hasPrevious ? revenue.PreviousUnits : null),
            Downloads = Figure(downloadsNow, downloadsBefore),
            PageViews = Figure(viewsNow, viewsBefore),
            Conversion = Figure(conversionNow, conversionBefore),
            AverageRating = Figure(ratingNow, ratingBefore),
            NewReviews = Figure(reviewsNow.Count, reviewsBefore.Count),
            RevenueCat = revenue.RevenueCat,
            Subscriptions = revenue.Subscriptions,
            RevenueEstimated = revenue.Estimated,
            Unconverted = revenue.Unconverted,
            Daily = [.. revenue.Daily.Select(d =>
            {
                var day = current.Where(m => m.Date == d.Date).ToList();

                return new DashboardDayDto
                {
                    Date = d.Date,
                    Revenue = d.Proceeds,
                    Downloads = day.Sum(m => m.Downloads ?? 0),
                    RevenueByApp = d.ByApp,
                    DownloadsByApp = day.GroupBy(m => m.StoreApp?.AppId ?? 0).ToDictionary(g => g.Key, g => g.Sum(m => m.Downloads ?? 0)),
                };
            })],
            Apps = [.. apps.OrderBy(a => a.DisplayOrder ?? int.MaxValue).ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase).Select(a =>
            {
                var mine = reviewsNow.Where(r => r.AppId == a.Id).ToList();
                var appVersions = versions.Where(v => v.AppId == a.Id).ToList();

                return new DashboardAppDto
                {
                    AppId = a.Id,
                    Name = a.Name,
                    IconUrl = a.IconUrl,
                    Revenue = Figure(revenueByApp.TryGetValue(a.Id, out var now) ? now : hasPrevious || revenueByApp.Count > 0 ? 0 : null, revenueBeforeByApp.TryGetValue(a.Id, out var before) ? before : null),
                    Downloads = Figure(SumOf(current.Where(m => m.StoreApp?.AppId == a.Id).Select(m => m.Downloads)), SumOf(previous.Where(m => m.StoreApp?.AppId == a.Id).Select(m => m.Downloads))),
                    AverageRating = Average(mine) is decimal rating ? (double)rating : null,
                    NewReviews = mine.Count,
                    Versions = [.. appVersions.GroupBy(v => v.Store).Select(g => g.OrderByDescending(v => v.ChangedDate).First())
                                              .OrderBy(v => v.Store)
                                              .Select(v => new DashboardVersionDto { Store = v.Store, Version = v.VersionString, State = v.State, ChangedDate = v.ChangedDate })],
                    RevenueCat = revenue.RevenueCatByApp.GetValueOrDefault(a.Id),
                    Subscriptions = revenue.SubscriptionsByApp.GetValueOrDefault(a.Id),
                    LastReleaseDate = appVersions.Where(v => _released.Contains(v.State ?? string.Empty)).Select(v => (DateTime?)v.ChangedDate).DefaultIfEmpty(null).Max(),
                };
            })],
        };
    }

    /// <summary>
    /// The failed jobs that still need attention: a failure is dropped when a later job of the same kind, store and app
    /// succeeded (the next run fixed it, e.g. a store's passing 503), and when its app no longer exists.
    /// </summary>
    /// <param name="failed">Failed jobs of the window.</param>
    /// <param name="succeeded">Succeeded jobs of the window (kind, store, app, end date).</param>
    /// <param name="names">Names of the organization's apps, by id.</param>
    /// <returns></returns>
    public static List<StoreJob> StillFailing(IEnumerable<StoreJob> failed, IEnumerable<StoreJob> succeeded, IReadOnlyDictionary<int, string> names)
    {
        var lastSuccess = succeeded.GroupBy(j => (j.Kind, j.Store, j.AppId))
                                   .ToDictionary(g => g.Key, g => g.Max(j => j.EndDate));

        return [.. failed.Where(j => (j.AppId is not int appId || names.ContainsKey(appId))
                                    && !(lastSuccess.TryGetValue((j.Kind, j.Store, j.AppId), out var success) && success > j.EndDate))];
    }

    /// <summary>
    /// What needs attention, most urgent first: refused credentials and open rejections, then failures, then what waits.
    /// </summary>
    public static List<AttentionItemDto> Attention(IReadOnlyDictionary<int, string> names,
                                                   IEnumerable<RejectionCase> rejections,
                                                   IEnumerable<ChangePlan> plans,
                                                   IEnumerable<StoreConnection> connections,
                                                   IEnumerable<StoreJob> jobs,
                                                   IReadOnlyCollection<PackageAlert> packageAlerts,
                                                   IEnumerable<EasBuild> easBuilds,
                                                   DateTime now)
    {
        string Name(int? appId) => appId is int id && names.TryGetValue(id, out var name) ? name : null;

        var items = new List<AttentionItemDto>();

        items.AddRange(connections.Select(c => new AttentionItemDto
        {
            Kind = "credential",
            Title = c.Name,
            Detail = c.Status == ConnectionStatus.Rejected ? "rejected" : "expiring",
            Link = "/connections",
            Date = c.SecretExpiryDate,
            Severity = c.Status == ConnectionStatus.Rejected || c.SecretExpiryDate < now ? "danger" : "warning",
        }));
        items.AddRange(rejections.Select(r => new AttentionItemDto
        {
            Kind = "rejection",
            Title = Name(r.AppId),
            Detail = $"{r.Store} {r.VersionString}".Trim(),
            AppId = r.AppId,
            Link = $"/apps/{r.AppId}/rejections/{r.Id}",
            Date = r.OpenedDate,
            Severity = "danger",
        }));
        items.AddRange(jobs.Select(j => new AttentionItemDto
        {
            Kind = "job",
            Title = j.Kind.ToString(),
            Detail = j.Error,
            AppId = j.AppId,
            Link = $"/activity/jobs/{j.Id}",
            Date = j.EndDate,
            Severity = "danger",
        }));
        items.AddRange(easBuilds.Select(b => new AttentionItemDto
        {
            Kind = "eas",
            Title = Name(b.AppId),
            Detail = $"{b.Platform} {b.Profile}: {b.ErrorMessage}".Trim(),
            AppId = b.AppId,
            Link = $"/apps/{b.AppId}/eas",
            Date = b.FinishedDate,
            Severity = "danger",
        }));
        items.AddRange(plans.Select(p => new AttentionItemDto
        {
            Kind = "plan",
            Title = p.Title,
            Detail = Name(p.AppId),
            AppId = p.AppId,
            Link = $"/activity/plans/{p.Id}",
            Date = p.ExpiryDate,
            Severity = "warning",
        }));

        if (packageAlerts.Count > 0)
        {
            items.Add(new AttentionItemDto
            {
                Kind = "package",
                Title = packageAlerts.Count.ToString(CultureInfo.InvariantCulture),
                Link = "/registries",
                Date = packageAlerts.Max(a => a.OpenedDate),
                Severity = "warning",
            });
        }

        return [.. items.OrderBy(i => i.Severity == "danger" ? 0 : 1).ThenByDescending(i => i.Date ?? DateTime.MinValue)];
    }

    /// <summary>
    /// A figure with its change against the previous period.
    /// </summary>
    public static DashboardFigureDto Figure(decimal? value, decimal? previous) => new() { Value = value, Previous = previous, Change = RevenueRules.Change(value, previous) };

    /// <summary>
    /// A count with its change against the previous period.
    /// </summary>
    public static DashboardFigureDto Figure(long? value, long? previous) => Figure((decimal?)value, (decimal?)previous);

    /// <summary>
    /// The sum of the values that are there; null when none is.
    /// </summary>
    public static long? SumOf(IEnumerable<long?> values)
    {
        var present = values.Where(v => v.HasValue).ToList();

        return present.Count == 0 ? null : present.Sum();
    }

    private static decimal? Rate(long? downloads, long? views) => downloads is long d && views is long v && v > 0 ? Math.Round((decimal)d / v, 4) : null;

    private static decimal? Average(IReadOnlyCollection<StoreReview> reviews) => reviews.Count == 0 ? null : Math.Round((decimal)reviews.Average(r => r.Rating), 2);
}
