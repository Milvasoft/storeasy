using Storeasy.Application.Dtos.MarketingDtos;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using System.Globalization;

namespace Storeasy.Application.Utils.Marketing;

/// <summary>
/// The rows the marketing screen is built from, for the period and the one before it.
/// </summary>
/// <param name="From">First day.</param>
/// <param name="To">Last day.</param>
/// <param name="PreviousFrom">First day of the previous period.</param>
/// <param name="PreviousTo">Last day of the previous period.</param>
/// <param name="Revenue">Revenue report of the period.</param>
/// <param name="HasRevenueSource">Whether a store connection delivers sales reports.</param>
/// <param name="Sites">Sites.</param>
/// <param name="Traffic">Daily rows of the sites.</param>
/// <param name="Metrics">Store page metrics, each with its app.</param>
public sealed record MarketingRows(DateOnly From,
                                   DateOnly To,
                                   DateOnly PreviousFrom,
                                   DateOnly PreviousTo,
                                   RevenueReportDto Revenue,
                                   bool HasRevenueSource,
                                   IReadOnlyList<MarketingSite> Sites,
                                   IReadOnlyList<SiteTrafficDay> Traffic,
                                   IReadOnlyList<StoreMetric> Metrics);

/// <summary>
/// Builds the marketing screen from rows already read (pure, unit tested).
/// </summary>
public static class MarketingFigures
{
    /// <summary>
    /// Latest day of the period with Google Search data, over every site: Search Console is two or three days behind, and a
    /// site without a single impression on a day has no row for it.
    /// </summary>
    public static DateOnly? SearchThrough(MarketingRows rows)
        => rows.Traffic.Where(d => d.Date >= rows.From && d.Date <= rows.To && d.SearchImpressions.HasValue).Select(d => (DateOnly?)d.Date).DefaultIfEmpty(null).Max();

    /// <summary>
    /// Totals of the organization and one row per project: <paramref name="apps"/> in the order given, then the sites without
    /// an app by name.
    /// </summary>
    public static MarketingOverviewDto Overview(MarketingRows rows, IEnumerable<App> apps, Func<MarketingSite, MarketingSiteDto> siteDto) => new()
    {
        From = rows.From,
        To = rows.To,
        PreviousFrom = rows.PreviousFrom,
        PreviousTo = rows.PreviousTo,
        Currency = rows.Revenue.Currency,
        HasRevenueSource = rows.HasRevenueSource,
        SearchThrough = SearchThrough(rows),
        Totals = Figures(rows, rows.Sites, rows.Metrics, rows.HasRevenueSource ? rows.Revenue.Proceeds : null, rows.Revenue.PreviousByApp.Count > 0 ? rows.Revenue.PreviousProceeds : null),
        Daily = Daily(rows, rows.Sites, rows.Metrics, rows.HasRevenueSource ? d => d.Proceeds : null),
        Projects = [.. apps.Select(a => AppProject(rows, a, siteDto)),
                    .. rows.Sites.Where(s => s.AppId == null).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).Select(s => SiteProject(rows, s, siteDto))],
    };

    /// <summary>
    /// An app with its sites in detail.
    /// </summary>
    public static MarketingProjectDetailDto AppDetail(MarketingRows rows, App app, Func<MarketingSite, MarketingSiteDto> siteDto)
        => Detail(rows,
                  AppProject(rows, app, siteDto),
                  SitesOf(rows, app.Id),
                  Daily(rows, SitesOf(rows, app.Id), MetricsOf(rows, app.Id), rows.HasRevenueSource ? d => d.ByApp.GetValueOrDefault(app.Id) : null),
                  siteDto);

    /// <summary>
    /// A site without an app in detail.
    /// </summary>
    public static MarketingProjectDetailDto SiteDetail(MarketingRows rows, MarketingSite site, Func<MarketingSite, MarketingSiteDto> siteDto)
        => Detail(rows, SiteProject(rows, site, siteDto), [site], Daily(rows, [site], [], null), siteDto);

    private static MarketingProjectDetailDto Detail(MarketingRows rows, MarketingProjectDto project, List<MarketingSite> sites, List<MarketingDayDto> daily, Func<MarketingSite, MarketingSiteDto> siteDto) => new()
    {
        From = rows.From,
        To = rows.To,
        Currency = rows.Revenue.Currency,
        SearchThrough = SearchThrough(rows),
        Project = project,
        Daily = daily,
        Sites = [.. sites.Select(s => new MarketingSiteDetailDto
        {
            Site = siteDto(s),
            Figures = Figures(rows, [s], [], null, null),
            Engagement = Engagement([.. rows.Traffic.Where(d => d.SiteId == s.Id && d.Date >= rows.From && d.Date <= rows.To)]),
            Highlights = s.Highlights,
        })],
    };

    private static MarketingProjectDto AppProject(MarketingRows rows, App app, Func<MarketingSite, MarketingSiteDto> siteDto)
    {
        var sites = SitesOf(rows, app.Id);
        var key = app.Id.ToString(CultureInfo.InvariantCulture);

        return new MarketingProjectDto
        {
            AppId = app.Id,
            Name = app.Name,
            IconUrl = app.IconUrl,
            Sites = [.. sites.Select(siteDto)],
            Figures = Figures(rows, sites, MetricsOf(rows, app.Id), rows.HasRevenueSource ? rows.Revenue.ByApp.Find(s => s.Key == key)?.Proceeds ?? 0 : null, rows.Revenue.PreviousByApp.Find(s => s.Key == key)?.Proceeds),
        };
    }

    private static MarketingProjectDto SiteProject(MarketingRows rows, MarketingSite site, Func<MarketingSite, MarketingSiteDto> siteDto) => new()
    {
        SiteId = site.Id,
        Name = site.Name,
        Sites = [siteDto(site)],
        Figures = Figures(rows, [site], [], null, null),
    };

    private static List<MarketingSite> SitesOf(MarketingRows rows, int appId) => [.. rows.Sites.Where(s => s.AppId == appId).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)];

    private static List<StoreMetric> MetricsOf(MarketingRows rows, int appId) => [.. rows.Metrics.Where(m => m.StoreApp?.AppId == appId)];

    private static MarketingFiguresDto Figures(MarketingRows rows, IReadOnlyList<MarketingSite> sites, IReadOnlyList<StoreMetric> metrics, decimal? revenue, decimal? previousRevenue)
    {
        var siteIds = sites.Select(s => s.Id).ToHashSet();
        var searchIds = sites.Where(s => s.SearchLatestDate.HasValue).Select(s => s.Id).ToHashSet();
        var now = rows.Traffic.Where(d => siteIds.Contains(d.SiteId) && d.Date >= rows.From && d.Date <= rows.To).ToList();
        var before = rows.Traffic.Where(d => siteIds.Contains(d.SiteId) && d.Date >= rows.PreviousFrom && d.Date <= rows.PreviousTo).ToList();
        var metricsNow = metrics.Where(m => m.Date >= rows.From && m.Date <= rows.To).ToList();
        var metricsBefore = metrics.Where(m => m.Date >= rows.PreviousFrom && m.Date <= rows.PreviousTo).ToList();

        // The missing last days of the search data must not look like a drop: as many days of both periods are compared.
        var through = searchIds.Count == 0 ? null : SearchThrough(rows);
        var searchNow = now.Where(d => searchIds.Contains(d.SiteId) && d.Date <= through).ToList();
        var searchBefore = through is DateOnly last ? before.Where(d => searchIds.Contains(d.SiteId) && d.Date <= last.AddDays(rows.PreviousFrom.DayNumber - rows.From.DayNumber)).ToList() : [];

        return new MarketingFiguresDto
        {
            Visits = DashboardFigures.Figure(DashboardFigures.SumOf(now.Select(d => (long?)d.Visits)), DashboardFigures.SumOf(before.Select(d => (long?)d.Visits))),
            SearchClicks = DashboardFigures.Figure(through == null ? null : searchNow.Sum(d => d.SearchClicks ?? 0), DashboardFigures.SumOf(searchBefore.Select(d => d.SearchClicks))),
            SearchImpressions = DashboardFigures.Figure(through == null ? null : searchNow.Sum(d => d.SearchImpressions ?? 0), DashboardFigures.SumOf(searchBefore.Select(d => d.SearchImpressions))),
            SearchPosition = new DashboardFigureDto { Value = Position(searchNow), Previous = Position(searchBefore) },
            StorePageViews = DashboardFigures.Figure(DashboardFigures.SumOf(metricsNow.Select(m => m.PageViews)), DashboardFigures.SumOf(metricsBefore.Select(m => m.PageViews))),
            Downloads = DashboardFigures.Figure(DashboardFigures.SumOf(metricsNow.Select(m => m.Downloads)), DashboardFigures.SumOf(metricsBefore.Select(m => m.Downloads))),
            Revenue = DashboardFigures.Figure(revenue, revenue == null ? null : previousRevenue),
        };
    }

    private static List<MarketingDayDto> Daily(MarketingRows rows, IReadOnlyList<MarketingSite> sites, IReadOnlyList<StoreMetric> metrics, Func<RevenueDayDto, decimal> revenueOf)
    {
        var siteIds = sites.Select(s => s.Id).ToHashSet();
        var traffic = rows.Traffic.Where(d => siteIds.Contains(d.SiteId)).ToLookup(d => d.Date);
        var downloads = metrics.ToLookup(m => m.Date);
        var revenue = revenueOf == null ? [] : rows.Revenue.Daily.ToDictionary(d => d.Date, revenueOf);
        var through = sites.Any(s => s.SearchLatestDate.HasValue) ? SearchThrough(rows) : null;

        return [.. Enumerable.Range(0, rows.To.DayNumber - rows.From.DayNumber + 1).Select(i => rows.From.AddDays(i)).Select(day => new MarketingDayDto
        {
            Date = day,
            Visits = DashboardFigures.SumOf(traffic[day].Select(d => (long?)d.Visits)),
            SearchClicks = day <= through ? traffic[day].Sum(d => d.SearchClicks ?? 0) : null,
            Downloads = DashboardFigures.SumOf(downloads[day].Select(m => m.Downloads)),
            Revenue = revenueOf == null ? null : revenue.GetValueOrDefault(day),
        })];
    }

    private static decimal? Position(IReadOnlyCollection<SiteTrafficDay> days)
    {
        var impressions = days.Sum(d => d.SearchImpressions ?? 0);

        return impressions == 0 ? null : Math.Round((decimal)(days.Sum(d => (d.SearchPosition ?? 0) * (d.SearchImpressions ?? 0)) / impressions), 1);
    }

    private static SiteEngagementDto Engagement(IReadOnlyCollection<SiteTrafficDay> days)
    {
        var visits = days.Sum(d => d.Visits);

        return visits == 0 ? null : new SiteEngagementDto
        {
            PagesPerVisit = Math.Round((double)days.Sum(d => d.PageViews) / visits, 1),
            BounceRate = Math.Round(days.Sum(d => d.BounceRate * d.Visits) / visits, 4),
            VisitSeconds = Math.Round(days.Sum(d => d.VisitSeconds * d.Visits) / visits),
        };
    }
}
