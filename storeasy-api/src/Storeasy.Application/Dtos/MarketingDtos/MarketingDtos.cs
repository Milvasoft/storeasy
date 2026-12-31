using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Domain.Enums;
using Storeasy.Domain.JsonModels;

namespace Storeasy.Application.Dtos.MarketingDtos;

/// <summary>
/// Result of a marketing read job.
/// </summary>
/// <param name="Sites">Sites read.</param>
/// <param name="Rows">Days written.</param>
/// <param name="Failed">Sites not read, in whole or in part, with the reason.</param>
public sealed record MarketingSyncSummary(int Sites, int Rows, List<string> Failed);

/// <summary>
/// The organization's OpenPanel: never the client secret.
/// </summary>
public class OpenPanelConnectionDto
{
    /// <summary>Address of the API.</summary>
    public string BaseUrl { get; set; }

    /// <summary>Client id.</summary>
    public string ClientId { get; set; }

    /// <summary>Whether every OpenPanel project gets a site here by itself.</summary>
    public bool FollowProjects { get; set; }

    /// <summary>Result of the last check.</summary>
    public ConnectionStatus Status { get; set; }

    /// <summary>When OpenPanel last accepted the client.</summary>
    public DateTime? LastVerifiedDate { get; set; }

    /// <summary>Why the last check or read failed.</summary>
    public string LastVerifyError { get; set; }
}

/// <summary>
/// An OpenPanel project the client reaches.
/// </summary>
public class OpenPanelProjectDto
{
    /// <summary>Project id.</summary>
    public string Id { get; set; }

    /// <summary>Name.</summary>
    public string Name { get; set; }

    /// <summary>Address of its site, when OpenPanel has one.</summary>
    public string Url { get; set; }

    /// <summary>Marketing site that uses it.</summary>
    public int? SiteId { get; set; }
}

/// <summary>
/// A website followed on the marketing screen.
/// </summary>
public class MarketingSiteDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>App it belongs to; null for a site without a store app.</summary>
    public int? AppId { get; set; }

    /// <summary>Name.</summary>
    public string Name { get; set; }

    /// <summary>Address.</summary>
    public string Url { get; set; }

    /// <summary>OpenPanel project id.</summary>
    public string ProjectId { get; set; }

    /// <summary>OpenPanel project name.</summary>
    public string ProjectName { get; set; }

    /// <summary>The project in OpenPanel's own dashboard; null when the address is not known.</summary>
    public string DashboardUrl { get; set; }

    /// <summary>Latest day with Google Search data; null while OpenPanel has none for the project.</summary>
    public DateOnly? SearchLatestDate { get; set; }

    /// <summary>When its visits were last read.</summary>
    public DateTime? SyncedDate { get; set; }

    /// <summary>Why the last read failed, in whole or in part.</summary>
    public string SyncError { get; set; }
}

/// <summary>
/// Where the marketing screen's site figures come from.
/// </summary>
public class MarketingSourcesDto
{
    /// <summary>The OpenPanel connection; null while there is none.</summary>
    public OpenPanelConnectionDto Connection { get; set; }

    /// <summary>Sites.</summary>
    public List<MarketingSiteDto> Sites { get; set; } = [];
}

/// <summary>
/// The marketing figures of a period for one project or for all of them. A figure without a value has no source.
/// </summary>
public class MarketingFiguresDto
{
    /// <summary>Visits (sessions) of the sites.</summary>
    public DashboardFigureDto Visits { get; set; }

    /// <summary>Clicks on Google Search results.</summary>
    public DashboardFigureDto SearchClicks { get; set; }

    /// <summary>Times shown in Google Search results.</summary>
    public DashboardFigureDto SearchImpressions { get; set; }

    /// <summary>Average position in Google Search results, weighted by impressions. Lower is better, so no change is given.</summary>
    public DashboardFigureDto SearchPosition { get; set; }

    /// <summary>Store page views.</summary>
    public DashboardFigureDto StorePageViews { get; set; }

    /// <summary>Downloads of the apps: the stores and the organization's own store.</summary>
    public DashboardFigureDto Downloads { get; set; }

    /// <summary>Downloads of the packages as their registries count them, automated ones included; kept apart from the apps.</summary>
    public DashboardFigureDto PackageDownloads { get; set; }

    /// <summary>Proceeds from the store sales reports, in the reporting currency.</summary>
    public DashboardFigureDto Revenue { get; set; }
}

/// <summary>
/// One day of the marketing figures; null where there is no source or the day has not arrived yet.
/// </summary>
public class MarketingDayDto
{
    /// <summary>Day.</summary>
    public DateOnly Date { get; set; }

    /// <summary>Visits.</summary>
    public long? Visits { get; set; }

    /// <summary>Clicks on Google Search results.</summary>
    public long? SearchClicks { get; set; }

    /// <summary>Downloads of the apps.</summary>
    public long? Downloads { get; set; }

    /// <summary>Downloads of the packages.</summary>
    public long? PackageDownloads { get; set; }

    /// <summary>Proceeds.</summary>
    public decimal? Revenue { get; set; }
}

/// <summary>
/// An app of a marketing project.
/// </summary>
/// <param name="Id">App id.</param>
/// <param name="Name">Name.</param>
/// <param name="IconUrl">Icon.</param>
public sealed record MarketingAppDto(int Id, string Name, string IconUrl);

/// <summary>
/// A package of a marketing project.
/// </summary>
/// <param name="Id">Tracked package id.</param>
/// <param name="Name">Name on its registry.</param>
/// <param name="Registry">Registry.</param>
public sealed record MarketingPackageDto(int Id, string Name, PackageRegistry Registry);

/// <summary>
/// One row of the marketing screen. Exactly one of the ids is set: a project the organization put together, or an app, a
/// site, a package group or a package that belongs to none.
/// </summary>
public class MarketingProjectDto
{
    /// <summary>Marketing project.</summary>
    public int? ProjectId { get; set; }

    /// <summary>App, with its sites and packages.</summary>
    public int? AppId { get; set; }

    /// <summary>Site without an app.</summary>
    public int? SiteId { get; set; }

    /// <summary>Package group.</summary>
    public int? PackageGroupId { get; set; }

    /// <summary>Package without an app and a group.</summary>
    public int? PackageId { get; set; }

    /// <summary>Name.</summary>
    public string Name { get; set; }

    /// <summary>Icon of its first app that has one.</summary>
    public string IconUrl { get; set; }

    /// <summary>Its apps.</summary>
    public List<MarketingAppDto> Apps { get; set; } = [];

    /// <summary>Its packages.</summary>
    public List<MarketingPackageDto> Packages { get; set; } = [];

    /// <summary>Its sites.</summary>
    public List<MarketingSiteDto> Sites { get; set; } = [];

    /// <summary>Figures.</summary>
    public MarketingFiguresDto Figures { get; set; }
}

/// <summary>
/// Every project of the organization side by side.
/// </summary>
public class MarketingOverviewDto
{
    /// <summary>First day.</summary>
    public DateOnly From { get; set; }

    /// <summary>Last day.</summary>
    public DateOnly To { get; set; }

    /// <summary>First day of the previous period.</summary>
    public DateOnly PreviousFrom { get; set; }

    /// <summary>Last day of the previous period.</summary>
    public DateOnly PreviousTo { get; set; }

    /// <summary>Reporting currency.</summary>
    public string Currency { get; set; }

    /// <summary>Whether an OpenPanel is connected.</summary>
    public bool HasConnection { get; set; }

    /// <summary>Whether a store connection delivers sales reports.</summary>
    public bool HasRevenueSource { get; set; }

    /// <summary>Latest day with Google Search data in the period: the search figures end here and are compared with as many days of the previous period.</summary>
    public DateOnly? SearchThrough { get; set; }

    /// <summary>Totals of every project.</summary>
    public MarketingFiguresDto Totals { get; set; }

    /// <summary>Totals by day.</summary>
    public List<MarketingDayDto> Daily { get; set; } = [];

    /// <summary>Every project: the ones put together, then the apps in their order, the sites, the package groups and the packages that belong to none.</summary>
    public List<MarketingProjectDto> Projects { get; set; } = [];
}

/// <summary>
/// How the visits of a period went.
/// </summary>
public class SiteEngagementDto
{
    /// <summary>Pages per visit.</summary>
    public double PagesPerVisit { get; set; }

    /// <summary>Share of the visits that left after one page (0 to 1).</summary>
    public double BounceRate { get; set; }

    /// <summary>Average length of a visit in seconds.</summary>
    public double VisitSeconds { get; set; }
}

/// <summary>
/// A site of a project with its own figures.
/// </summary>
public class MarketingSiteDetailDto
{
    /// <summary>The site.</summary>
    public MarketingSiteDto Site { get; set; }

    /// <summary>Its visits and Google Search figures; the store figures are left out.</summary>
    public MarketingFiguresDto Figures { get; set; }

    /// <summary>How its visits went; null without a visit in the period.</summary>
    public SiteEngagementDto Engagement { get; set; }

    /// <summary>Largest visit sources, Google searches and search landing pages of the 28 days before the last read (not of the period asked for).</summary>
    public SiteHighlights Highlights { get; set; }
}

/// <summary>
/// One project of the marketing screen in detail.
/// </summary>
public class MarketingProjectDetailDto
{
    /// <summary>First day.</summary>
    public DateOnly From { get; set; }

    /// <summary>Last day.</summary>
    public DateOnly To { get; set; }

    /// <summary>Reporting currency.</summary>
    public string Currency { get; set; }

    /// <summary>Latest day with Google Search data in the period.</summary>
    public DateOnly? SearchThrough { get; set; }

    /// <summary>The project and its figures.</summary>
    public MarketingProjectDto Project { get; set; }

    /// <summary>By day.</summary>
    public List<MarketingDayDto> Daily { get; set; } = [];

    /// <summary>Its sites, each with its own figures.</summary>
    public List<MarketingSiteDetailDto> Sites { get; set; } = [];

    /// <summary>Its packages, each with its own downloads.</summary>
    public List<MarketingPackageDetailDto> Packages { get; set; } = [];
}

/// <summary>
/// A package of a project with its own downloads.
/// </summary>
public class MarketingPackageDetailDto
{
    /// <summary>The package.</summary>
    public MarketingPackageDto Package { get; set; }

    /// <summary>Its downloads in the period; without a value the registry gives no daily count yet.</summary>
    public DashboardFigureDto Downloads { get; set; }

    /// <summary>All time downloads; null where the registry gives none.</summary>
    public long? TotalDownloads { get; set; }
}

/// <summary>
/// A project the organization put together.
/// </summary>
/// <param name="Id">Id.</param>
/// <param name="Name">Name.</param>
public sealed record MarketingProjectNameDto(int Id, string Name);

/// <summary>
/// Something a project can be made of: an app, a site without an app, a package group, or a package without either.
/// </summary>
public class MarketingPartDto
{
    /// <summary>What it is.</summary>
    public MarketingPartKind Kind { get; set; }

    /// <summary>Id of the app, site, package group or package.</summary>
    public int Id { get; set; }

    /// <summary>Name.</summary>
    public string Name { get; set; }

    /// <summary>Address of a site.</summary>
    public string Url { get; set; }

    /// <summary>Registry of a package.</summary>
    public PackageRegistry? Registry { get; set; }

    /// <summary>Project it belongs to; null for one with a row of its own.</summary>
    public int? ProjectId { get; set; }
}

/// <summary>
/// The projects the organization put together and everything a project can be made of.
/// </summary>
public class MarketingProjectsDto
{
    /// <summary>Projects by name.</summary>
    public List<MarketingProjectNameDto> Projects { get; set; } = [];

    /// <summary>Parts: apps, sites, package groups, packages.</summary>
    public List<MarketingPartDto> Parts { get; set; } = [];
}
