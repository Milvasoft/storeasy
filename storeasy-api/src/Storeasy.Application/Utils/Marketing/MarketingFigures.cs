using Storeasy.Application.Dtos.MarketingDtos;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using System.Globalization;

namespace Storeasy.Application.Utils.Marketing;

/// <summary>
/// A row of the marketing screen: a marketing project when <paramref name="Kind"/> is null, otherwise an app or a site
/// that belongs to none.
/// </summary>
/// <param name="Kind">What it is; null for a marketing project.</param>
/// <param name="Id">Its id.</param>
public readonly record struct MarketingKey(MarketingPartKind? Kind, int Id);

/// <summary>
/// The rows the marketing screen is built from, for the period and the one before it.
/// </summary>
public sealed record MarketingRows
{
    /// <summary>First day.</summary>
    public DateOnly From { get; init; }

    /// <summary>Last day.</summary>
    public DateOnly To { get; init; }

    /// <summary>First day of the previous period.</summary>
    public DateOnly PreviousFrom { get; init; }

    /// <summary>Last day of the previous period.</summary>
    public DateOnly PreviousTo { get; init; }

    /// <summary>Revenue report of the period.</summary>
    public RevenueReportDto Revenue { get; init; }

    /// <summary>Whether a store connection delivers sales reports.</summary>
    public bool HasRevenueSource { get; init; }

    /// <summary>Projects the organization put together.</summary>
    public IReadOnlyList<MarketingProject> Projects { get; init; } = [];

    /// <summary>Apps in the order they are shown; the hidden ones have no row of their own.</summary>
    public IReadOnlyList<App> Apps { get; init; } = [];

    /// <summary>Sites.</summary>
    public IReadOnlyList<MarketingSite> Sites { get; init; } = [];

    /// <summary>Daily rows of the sites.</summary>
    public IReadOnlyList<SiteTrafficDay> Traffic { get; init; } = [];

    /// <summary>Store page metrics, each with its app.</summary>
    public IReadOnlyList<StoreMetric> Metrics { get; init; } = [];
}

/// <summary>
/// Which row of the marketing screen each app and site belongs to. A project the organization put together comes first; then a
/// site goes with its app. The rest stands on its own.
/// </summary>
public sealed class MarketingOwners
{
    private readonly Dictionary<(MarketingPartKind, int), int> _claims = [];

    /// <inheritdoc cref="MarketingOwners"/>
    public MarketingOwners(IEnumerable<MarketingProject> projects)
    {
        foreach (var project in projects.OrderBy(p => p.Id))
        {
            foreach (var part in project.Parts ?? [])
                _claims.TryAdd((part.Kind, part.Id), project.Id);
        }
    }

    /// <summary>The project a part was put into; null when it was not.</summary>
    public int? ProjectOf(MarketingPartKind kind, int id) => _claims.TryGetValue((kind, id), out var project) ? project : null;

    /// <summary>Row of an app.</summary>
    public MarketingKey OfApp(int id) => Claimed(MarketingPartKind.App, id) ?? new(MarketingPartKind.App, id);

    /// <summary>Row of a site.</summary>
    public MarketingKey Of(MarketingSite site)
        => Claimed(MarketingPartKind.Site, site.Id) ?? (site.AppId is int appId ? OfApp(appId) : new MarketingKey(MarketingPartKind.Site, site.Id));

    private MarketingKey? Claimed(MarketingPartKind kind, int id) => ProjectOf(kind, id) is int project ? new MarketingKey(null, project) : null;
}

/// <summary>
/// Builds the marketing screen from rows already read (pure, unit tested).
/// </summary>
public static class MarketingFigures
{
    /// <summary>
    /// One row of the screen with what it is made of.
    /// </summary>
    private sealed record Unit(MarketingKey Key, string Name, List<App> Apps, List<MarketingSite> Sites);

    /// <summary>
    /// Latest day of the period with Google Search data, over every site: Search Console is two or three days behind, and a
    /// site without a single impression on a day has no row for it.
    /// </summary>
    public static DateOnly? SearchThrough(MarketingRows rows)
        => rows.Traffic.Where(d => d.Date >= rows.From && d.Date <= rows.To && d.SearchImpressions.HasValue).Select(d => (DateOnly?)d.Date).DefaultIfEmpty(null).Max();

    /// <summary>
    /// Totals of the organization and one row per project.
    /// </summary>
    public static MarketingOverviewDto Overview(MarketingRows rows, Func<MarketingSite, MarketingSiteDto> siteDto) => new()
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
        Projects = [.. Units(rows).Select(u => Project(rows, u, siteDto))],
    };

    /// <summary>
    /// The row <paramref name="key"/> belongs to in detail, so a part of a project opens its project; null when there is no
    /// such project, app or site.
    /// </summary>
    public static MarketingProjectDetailDto Detail(MarketingRows rows, MarketingKey key, Func<MarketingSite, MarketingSiteDto> siteDto)
    {
        if (RowOf(rows, key) is not MarketingKey row || UnitOf(rows, row) is not Unit unit)
            return null;

        return new MarketingProjectDetailDto
        {
            From = rows.From,
            To = rows.To,
            Currency = rows.Revenue.Currency,
            SearchThrough = SearchThrough(rows),
            Project = Project(rows, unit, siteDto),
            Daily = Daily(rows, unit.Sites, MetricsOf(rows, unit), HasRevenue(rows, unit) ? d => unit.Apps.Sum(a => d.ByApp.GetValueOrDefault(a.Id)) : null),
            Sites = [.. unit.Sites.Select(s => new MarketingSiteDetailDto
            {
                Site = siteDto(s),
                Figures = Figures(rows, [s], [], null, null),
                Engagement = Engagement([.. rows.Traffic.Where(d => d.SiteId == s.Id && d.Date >= rows.From && d.Date <= rows.To)]),
                Highlights = s.Highlights,
            })],
        };
    }

    /// <summary>
    /// What a project can be made of: everything with a row of its own, and what already is part of a project.
    /// </summary>
    public static List<MarketingPartDto> Parts(MarketingRows rows)
    {
        var owners = new MarketingOwners(rows.Projects);
        var known = rows.Projects.Select(p => p.Id).ToHashSet();

        List<(bool Own, MarketingPartDto Part)> parts =
        [
            .. rows.Apps.Select(a => (a.HiddenDate == null, new MarketingPartDto { Kind = MarketingPartKind.App, Id = a.Id, Name = a.Name })),
            .. ByName(rows.Sites, s => s.Name).Select(s => (s.AppId == null, new MarketingPartDto { Kind = MarketingPartKind.Site, Id = s.Id, Name = s.Name, Url = s.Url })),
        ];

        foreach (var (_, part) in parts)
            part.ProjectId = owners.ProjectOf(part.Kind, part.Id) is int project && known.Contains(project) ? project : null;

        return [.. parts.Where(p => p.Own || p.Part.ProjectId != null).Select(p => p.Part)];
    }

    /// <summary>
    /// Every row of the screen: the projects put together, then the apps in their order and the sites that belong to
    /// none.
    /// </summary>
    private static IEnumerable<Unit> Units(MarketingRows rows)
    {
        var owners = new MarketingOwners(rows.Projects);
        var apps = rows.Apps.ToLookup(a => owners.OfApp(a.Id));
        var sites = rows.Sites.ToLookup(owners.Of);

        Unit Make(MarketingKey key, string name)
            => new(key, name, [.. apps[key]], [.. ByName(sites[key], s => s.Name)]);

        return
        [
            .. ByName(rows.Projects, p => p.Name).Select(p => Make(new MarketingKey(null, p.Id), p.Name)),
            .. rows.Apps.Where(a => a.HiddenDate == null && owners.OfApp(a.Id).Kind != null).Select(a => Make(new MarketingKey(MarketingPartKind.App, a.Id), a.Name)),
            .. ByName(rows.Sites, s => s.Name).Where(s => owners.Of(s).Kind == MarketingPartKind.Site).Select(s => Make(new MarketingKey(MarketingPartKind.Site, s.Id), s.Name)),
        ];
    }

    private static MarketingKey? RowOf(MarketingRows rows, MarketingKey key)
    {
        var owners = new MarketingOwners(rows.Projects);

        return key.Kind switch
        {
            null => rows.Projects.Any(p => p.Id == key.Id) ? key : null,
            MarketingPartKind.App => rows.Apps.Any(a => a.Id == key.Id) ? owners.OfApp(key.Id) : null,
            MarketingPartKind.Site => rows.Sites.FirstOrDefault(s => s.Id == key.Id) is MarketingSite site ? owners.Of(site) : null,
            _ => null,
        };
    }

    /// <summary>
    /// The row <paramref name="key"/>; a hidden app has none on the screen, but can still be opened.
    /// </summary>
    private static Unit UnitOf(MarketingRows rows, MarketingKey key)
        => Units(key.Kind == MarketingPartKind.App ? rows with { Apps = [.. rows.Apps.Select(a => a.Id == key.Id ? new App { Id = a.Id, Name = a.Name, IconUrl = a.IconUrl } : a)] } : rows).FirstOrDefault(u => u.Key == key);

    private static IOrderedEnumerable<T> ByName<T>(IEnumerable<T> items, Func<T, string> name) => items.OrderBy(name, StringComparer.OrdinalIgnoreCase);

    private static bool HasRevenue(MarketingRows rows, Unit unit) => rows.HasRevenueSource && unit.Apps.Count > 0;

    private static MarketingProjectDto Project(MarketingRows rows, Unit unit, Func<MarketingSite, MarketingSiteDto> siteDto)
    {
        var keys = unit.Apps.Select(a => a.Id.ToString(CultureInfo.InvariantCulture)).ToHashSet(StringComparer.Ordinal);
        var before = rows.Revenue.PreviousByApp.Where(s => keys.Contains(s.Key)).ToList();

        int? Id(MarketingPartKind? kind) => unit.Key.Kind == kind ? unit.Key.Id : null;

        return new MarketingProjectDto
        {
            ProjectId = Id(null),
            AppId = Id(MarketingPartKind.App),
            SiteId = Id(MarketingPartKind.Site),
            Name = unit.Name,
            IconUrl = unit.Apps.Select(a => a.IconUrl).FirstOrDefault(url => !string.IsNullOrEmpty(url)),
            Apps = [.. unit.Apps.Select(a => new MarketingAppDto(a.Id, a.Name, a.IconUrl))],
            Sites = [.. unit.Sites.Select(siteDto)],
            Figures = Figures(rows,
                              unit.Sites,
                              MetricsOf(rows, unit),
                              HasRevenue(rows, unit) ? rows.Revenue.ByApp.Where(s => keys.Contains(s.Key)).Sum(s => s.Proceeds) : null,
                              before.Count == 0 ? null : before.Sum(s => s.Proceeds)),
        };
    }

    private static List<StoreMetric> MetricsOf(MarketingRows rows, Unit unit)
    {
        var appIds = unit.Apps.Select(a => a.Id).ToHashSet();

        return [.. rows.Metrics.Where(m => m.StoreApp?.AppId is int appId && appIds.Contains(appId))];
    }

    private static MarketingFiguresDto Figures(MarketingRows rows,
                                               IReadOnlyList<MarketingSite> sites,
                                               IReadOnlyList<StoreMetric> metrics,
                                               decimal? revenue,
                                               decimal? previousRevenue)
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

    private static List<MarketingDayDto> Daily(MarketingRows rows,
                                               IReadOnlyList<MarketingSite> sites,
                                               IReadOnlyList<StoreMetric> metrics,
                                               Func<RevenueDayDto, decimal> revenueOf)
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
