using Microsoft.EntityFrameworkCore;
using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application.Dtos.MarketingDtos;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Application.Utils.Marketing;
using Storeasy.Application.Utils.Models;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Enums;
using Storeasy.Domain.JsonModels;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Storeasy.Infrastructure.Marketing;

/// <summary>
/// <see cref="IMarketingService"/> (docs/marketing.md). The visits and the Google Search results of every site are read from
/// the organization's OpenPanel and kept as one row per site and day; the days of the last week are read again on every sync
/// because the search data arrives late. Downloads and store page views come from the store page metrics, revenue from the
/// store sales reports.
/// </summary>
/// <param name="connectionRepository"></param>
/// <param name="siteRepository"></param>
/// <param name="dayRepository"></param>
/// <param name="appRepository"></param>
/// <param name="metricRepository"></param>
/// <param name="feedRepository"></param>
/// <param name="revenueService"></param>
/// <param name="openPanel"></param>
/// <param name="urlGuard"></param>
/// <param name="secretProtector"></param>
/// <param name="storeJobQueue"></param>
/// <param name="auditTrail"></param>
/// <param name="options"></param>
/// <param name="timeProvider"></param>
public sealed class MarketingService(IStoreasyRepositoryBase<OpenPanelConnection> connectionRepository,
                                     IStoreasyRepositoryBase<MarketingSite> siteRepository,
                                     IStoreasyRepositoryBase<SiteTrafficDay> dayRepository,
                                     IStoreasyRepositoryBase<App> appRepository,
                                     IStoreasyRepositoryBase<StoreMetric> metricRepository,
                                     IStoreasyRepositoryBase<RevenueFeed> feedRepository,
                                     IRevenueService revenueService,
                                     IOpenPanelApi openPanel,
                                     IWebhookUrlGuard urlGuard,
                                     ISecretProtector secretProtector,
                                     IStoreJobQueue storeJobQueue,
                                     IAuditTrail auditTrail,
                                     MarketingOptions options,
                                     TimeProvider timeProvider) : IMarketingService
{
    private readonly IStoreasyRepositoryBase<OpenPanelConnection> _connectionRepository = connectionRepository;
    private readonly IStoreasyRepositoryBase<MarketingSite> _siteRepository = siteRepository;
    private readonly IStoreasyRepositoryBase<SiteTrafficDay> _dayRepository = dayRepository;
    private readonly IStoreasyRepositoryBase<App> _appRepository = appRepository;
    private readonly IStoreasyRepositoryBase<StoreMetric> _metricRepository = metricRepository;
    private readonly IStoreasyRepositoryBase<RevenueFeed> _feedRepository = feedRepository;
    private readonly IRevenueService _revenueService = revenueService;
    private readonly IOpenPanelApi _openPanel = openPanel;
    private readonly IWebhookUrlGuard _urlGuard = urlGuard;
    private readonly ISecretProtector _secretProtector = secretProtector;
    private readonly IStoreJobQueue _storeJobQueue = storeJobQueue;
    private readonly IAuditTrail _auditTrail = auditTrail;
    private readonly MarketingOptions _options = options;
    private readonly TimeProvider _timeProvider = timeProvider;

    /// <summary>
    /// The stored days of the sites being read, and which of them the read wrote.
    /// </summary>
    private sealed class DayBook(IEnumerable<SiteTrafficDay> stored)
    {
        private readonly Dictionary<(int, DateOnly), SiteTrafficDay> _days = stored.ToDictionary(d => (d.SiteId, d.Date));
        private readonly HashSet<SiteTrafficDay> _written = new(ReferenceEqualityComparer.Instance);

        public IReadOnlyCollection<SiteTrafficDay> Written => _written;

        public SiteTrafficDay Day(MarketingSite site, DateOnly date)
        {
            if (!_days.TryGetValue((site.Id, date), out var day))
            {
                day = new SiteTrafficDay { OrganizationId = site.OrganizationId, SiteId = site.Id, Date = date };
                _days[(site.Id, date)] = day;
            }

            _written.Add(day);

            return day;
        }
    }

    #region Sync

    /// <inheritdoc/>
    public async Task<MarketingSyncSummary> SyncAsync(IStoreJobContext context, CancellationToken cancellationToken)
    {
        var organizationId = context.OrganizationId;
        var connection = await ConnectionAsync(organizationId, cancellationToken) ?? throw new StoreJobException("The organization has no OpenPanel connection.", transient: false);
        var sites = await _siteRepository.GetAllAsync(s => s.OrganizationId == organizationId, cancellationToken: cancellationToken);

        if (sites.Count == 0)
            return new MarketingSyncSummary(0, 0, []);

        var today = Today();
        var first = sites.Min(s => FirstDay(today, s));
        var days = new DayBook(await _dayRepository.GetAllAsync(d => d.OrganizationId == organizationId && d.Date >= first, cancellationToken: cancellationToken));
        var failures = new List<StoreCallException>();

        // Each site on its own: one that cannot be read is noted on it, and the next one is still read.
        foreach (var site in sites)
        {
            if (await ReadSiteAsync(context, connection, site, days, today, cancellationToken) is StoreCallException failure)
                failures.Add(failure);
        }

        // One site that answers proves the client; the others say themselves what is wrong with them.
        Answered(connection, failures.Count == sites.Count ? failures[^1] : null);

        // A site removed or moved to another project while it was read has nothing left to note.
        var current = (await _siteRepository.GetAllAsync(s => s.OrganizationId == organizationId, projection: s => new MarketingSite { Id = s.Id, ProjectId = s.ProjectId }, cancellationToken: cancellationToken))
                      .ToDictionary(s => s.Id, s => s.ProjectId);
        var kept = sites.Where(s => current.GetValueOrDefault(s.Id) == s.ProjectId).ToList();
        var keptIds = kept.Select(s => s.Id).ToHashSet();
        var written = days.Written.Where(d => keptIds.Contains(d.SiteId)).ToList();

        try
        {
            await _dayRepository.AddRangeAsync([.. written.Where(d => d.Id == 0)], cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another read of the same days saved them first (unique key), or a site was just removed; the retry sees it.
            throw new StoreJobException("Another site read saved these days at the same time; trying again.", transient: true);
        }

        await _dayRepository.UpdateAsync([.. written.Where(d => d.Id != 0)], cancellationToken);
        await _siteRepository.UpdateAsync(kept, cancellationToken, s => s.SyncedDate, s => s.SyncError, s => s.SearchLatestDate, s => s.Highlights);
        await SaveAnswerAsync(connection, cancellationToken);

        return new MarketingSyncSummary(sites.Count - failures.Count, written.Count, [.. sites.Where(s => s.SyncError != null).Select(s => $"{s.Name}: {s.SyncError}")]);
    }

    /// <summary>
    /// Reads one site into <paramref name="days"/> and notes the result on it; returns the failure of the visits, or null. The
    /// Google Search data and the lists are extras: without them the visits are still kept.
    /// </summary>
    private async Task<StoreCallException> ReadSiteAsync(IStoreJobContext context,
                                                         OpenPanelConnection connection,
                                                         MarketingSite site,
                                                         DayBook days,
                                                         DateOnly today,
                                                         CancellationToken cancellationToken)
    {
        var step = await context.BeginStepAsync("openpanel.read", StepDirection.Inbound, site.Name, cancellationToken: cancellationToken);

        try
        {
            var access = Access(connection);
            var traffic = await _openPanel.GetTrafficAsync(access, site.ProjectId, OpenPanelRules.ReadFrom(today, OpenPanelRules.DayOf(site.SyncedDate), _options.BackfillDays), today.AddDays(-1), cancellationToken);

            foreach (var read in traffic)
            {
                var day = days.Day(site, read.Date);

                day.Visits = read.Visits;
                day.PageViews = read.PageViews;
                day.BounceRate = read.BounceRate;
                day.VisitSeconds = read.VisitSeconds;
            }

            site.SyncError = await ReadExtrasAsync(access, site, days, today, cancellationToken) is string missing ? Trim(missing, MarketingSite.LongMaxLength) : null;
            site.SyncedDate = _timeProvider.GetUtcNow().UtcDateTime;
            await context.EndStepAsync(step, site.SyncError == null ? StoreJobStepStatus.Succeeded : StoreJobStepStatus.Failed, site.SyncError ?? $"{traffic.Count} days.", cancellationToken);

            return null;
        }
        catch (StoreCallException ex)
        {
            site.SyncError = Trim(ex.Message, MarketingSite.LongMaxLength);
            await context.EndStepAsync(step, StoreJobStepStatus.Failed, site.SyncError, cancellationToken);

            return ex;
        }
    }

    /// <summary>
    /// Reads the Google Search days and the lists of a site; returns why they are missing, or null.
    /// </summary>
    private async Task<string> ReadExtrasAsync(OpenPanelAccess access, MarketingSite site, DayBook days, DateOnly today, CancellationToken cancellationToken)
    {
        try
        {
            var to = today.AddDays(-1);

            // Search Console may be connected long after the visits: its history is read whole when it first answers.
            var search = await _openPanel.GetSearchAsync(access, site.ProjectId, OpenPanelRules.ReadFrom(today, site.SearchLatestDate, _options.BackfillDays), to, cancellationToken);

            foreach (var read in search)
            {
                var day = days.Day(site, read.Date);

                day.SearchClicks = read.Clicks;
                day.SearchImpressions = read.Impressions;
                day.SearchPosition = read.Position;
                site.SearchLatestDate = site.SearchLatestDate is DateOnly latest && latest > read.Date ? latest : read.Date;
            }

            var highlights = new SiteHighlights { From = to.AddDays(1 - OpenPanelRules.HighlightDays), To = to };

            highlights.Referrers = await _openPanel.GetReferrersAsync(access, site.ProjectId, highlights.From, to, OpenPanelRules.HighlightRows, cancellationToken);

            if (site.SearchLatestDate != null)
            {
                highlights.Queries = await _openPanel.GetSearchQueriesAsync(access, site.ProjectId, highlights.From, to, OpenPanelRules.HighlightRows, cancellationToken);
                highlights.Pages = await _openPanel.GetSearchPagesAsync(access, site.ProjectId, highlights.From, to, OpenPanelRules.HighlightRows, cancellationToken);
            }

            site.Highlights = highlights;

            return null;
        }
        catch (StoreCallException ex)
        {
            return $"The visits were read, the Google Search data or the lists were not: {ex.Message}";
        }
    }

    /// <summary>
    /// The earliest day a read of <paramref name="site"/> may write.
    /// </summary>
    private DateOnly FirstDay(DateOnly today, MarketingSite site)
    {
        var visits = OpenPanelRules.ReadFrom(today, OpenPanelRules.DayOf(site.SyncedDate), _options.BackfillDays);
        var search = OpenPanelRules.ReadFrom(today, site.SearchLatestDate, _options.BackfillDays);

        return visits < search ? visits : search;
    }

    /// <inheritdoc/>
    public async Task<Response<List<long>>> QueueAsync(int organizationId, CancellationToken cancellationToken)
    {
        if (!await HasConnectionAsync(organizationId, cancellationToken))
            return Response<List<long>>.Error(null, MessageKey.OpenPanelConnectionMissing);

        return Response<List<long>>.Success([.. await EnqueueAsync([organizationId], cancellationToken)]);
    }

    /// <inheritdoc/>
    public async Task<int> QueueScheduledAsync(CancellationToken cancellationToken)
    {
        var connected = await _connectionRepository.GetAllAsync(c => true, projection: c => new OpenPanelConnection { OrganizationId = c.OrganizationId }, cancellationToken: cancellationToken);
        var withSites = (await _siteRepository.GetAllAsync(s => true, projection: s => new MarketingSite { OrganizationId = s.OrganizationId }, cancellationToken: cancellationToken)).Select(s => s.OrganizationId).ToHashSet();
        var organizationIds = connected.Select(c => c.OrganizationId).Where(withSites.Contains).ToList();

        if (organizationIds.Count > 0)
            await EnqueueAsync(organizationIds, cancellationToken);

        return organizationIds.Count;
    }

    #endregion

    #region Connection and sites

    /// <inheritdoc/>
    public async Task<Response<MarketingSourcesDto>> GetSourcesAsync(int organizationId, CancellationToken cancellationToken)
    {
        var connection = await ConnectionAsync(organizationId, cancellationToken);
        var sites = await SitesAsync(organizationId, cancellationToken);

        return Response<MarketingSourcesDto>.Success(new MarketingSourcesDto
        {
            Connection = connection == null ? null : ConnectionDto(connection),
            Sites = [.. sites.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).Select(s => SiteDto(s, connection?.BaseUrl))],
        });
    }

    /// <inheritdoc/>
    public async Task<Response<OpenPanelConnectionDto>> SaveConnectionAsync(int organizationId, string baseUrl, string clientId, string clientSecret, CancellationToken cancellationToken)
    {
        var address = OpenPanelRules.NormalizeBaseUrl(baseUrl);

        if (address == null || await _urlGuard.CheckAsync(address, cancellationToken) != null)
            return Response<OpenPanelConnectionDto>.Error(null, MessageKey.OpenPanelAddressInvalid);

        clientId = clientId.Trim();
        clientSecret = string.IsNullOrWhiteSpace(clientSecret) ? null : clientSecret.Trim();

        var connection = await ConnectionAsync(organizationId, cancellationToken) ?? new OpenPanelConnection { OrganizationId = organizationId };

        // The saved secret is only sent where it was saved for: another address or client needs its own.
        if (clientSecret == null && (connection.Id == 0 || connection.BaseUrl != address || connection.ClientId != clientId))
            return Response<OpenPanelConnectionDto>.Error(null, MessageKey.OpenPanelSecretRequired);

        try
        {
            await _openPanel.ListProjectsAsync(new OpenPanelAccess(address, clientId, clientSecret ?? OpenSecret(connection)), cancellationToken);
        }
        catch (StoreCallException ex)
        {
            return Response<OpenPanelConnectionDto>.Error(null, ProblemOf(ex));
        }

        if (clientSecret != null)
        {
            var sealedSecret = _secretProtector.Protect(Encoding.UTF8.GetBytes(clientSecret), Context(organizationId));

            connection.EncryptedSecret = sealedSecret.EncryptedSecret;
            connection.EncryptedDataKey = sealedSecret.EncryptedDataKey;
            connection.KeyVersion = sealedSecret.KeyVersion;
        }

        connection.BaseUrl = address;
        connection.ClientId = clientId;
        Answered(connection, null);

        if (connection.Id == 0)
            await _connectionRepository.AddAsync(connection, cancellationToken);
        else
            await _connectionRepository.UpdateAsync(connection, cancellationToken);

        await _auditTrail.WriteAsync(organizationId,
                                     AuditAction.OpenPanelConnectionSaved,
                                     connection.Id.ToString(CultureInfo.InvariantCulture),
                                     $"OpenPanel {connection.BaseUrl} saved with client {connection.ClientId}.",
                                     details: new { connection.BaseUrl, connection.ClientId },
                                     cancellationToken: cancellationToken);

        return Response<OpenPanelConnectionDto>.Success(ConnectionDto(connection));
    }

    /// <inheritdoc/>
    public async Task<Response<int>> RemoveConnectionAsync(int organizationId, CancellationToken cancellationToken)
    {
        var connection = await _connectionRepository.GetFirstOrDefaultAsync(c => c.OrganizationId == organizationId, projection: c => new OpenPanelConnection { Id = c.Id, BaseUrl = c.BaseUrl }, cancellationToken: cancellationToken);

        if (connection == null)
            return Response<int>.Error(0, MessageKey.OpenPanelConnectionMissing);

        var removed = await _connectionRepository.ExecuteDeleteAsync(c => c.Id == connection.Id && c.OrganizationId == organizationId, cancellationToken: cancellationToken);

        await _auditTrail.WriteAsync(organizationId, AuditAction.OpenPanelConnectionRemoved, connection.Id.ToString(CultureInfo.InvariantCulture), $"OpenPanel {connection.BaseUrl} removed.", details: new { connection.BaseUrl }, cancellationToken: cancellationToken);

        return Response<int>.Success(removed);
    }

    /// <inheritdoc/>
    public async Task<Response<List<OpenPanelProjectDto>>> ListProjectsAsync(int organizationId, CancellationToken cancellationToken)
    {
        var (projects, problem) = await ProjectsAsync(organizationId, cancellationToken);

        if (problem != null)
            return Response<List<OpenPanelProjectDto>>.Error(null, problem);

        var siteIds = (await _siteRepository.GetAllAsync(s => s.OrganizationId == organizationId, projection: s => new MarketingSite { Id = s.Id, ProjectId = s.ProjectId }, cancellationToken: cancellationToken))
                      .ToDictionary(s => s.ProjectId, s => s.Id);

        return Response<List<OpenPanelProjectDto>>.Success([.. projects.Select(p => new OpenPanelProjectDto
        {
            Id = p.Id,
            Name = p.Name,
            Url = OpenPanelRules.NormalizeSiteUrl(p.Domain) is { Length: > 0 } url ? url : null,
            SiteId = siteIds.TryGetValue(p.Id, out var siteId) ? siteId : null,
        })]);
    }

    /// <inheritdoc/>
    public async Task<Response<MarketingSiteDto>> SaveSiteAsync(int organizationId, int? siteId, int? appId, string name, string url, string projectId, CancellationToken cancellationToken)
    {
        projectId = projectId.Trim();

        var sites = await SitesAsync(organizationId, cancellationToken);
        var site = siteId == null ? new MarketingSite { OrganizationId = organizationId } : sites.Find(s => s.Id == siteId);

        if (site == null)
            return Response<MarketingSiteDto>.Error(null, MessageKey.MarketingSiteNotFound);

        if (appId != null && !await AppExistsAsync(organizationId, appId.Value, cancellationToken))
            return Response<MarketingSiteDto>.Error(null, MessageKey.AppNotFound);

        if (sites.Exists(s => s.Id != site.Id && s.ProjectId == projectId))
            return Response<MarketingSiteDto>.Error(null, MessageKey.MarketingSiteExists);

        var moved = site.ProjectId != projectId;

        // OpenPanel is only asked when the project changes, so a site can be renamed while it does not answer.
        if (moved)
        {
            var (projects, problem) = await ProjectsAsync(organizationId, cancellationToken);

            if (problem != null)
                return Response<MarketingSiteDto>.Error(null, problem);

            var project = projects.Find(p => p.Id == projectId);

            if (project == null)
                return Response<MarketingSiteDto>.Error(null, MessageKey.OpenPanelProjectNotFound);

            site.ProjectId = Trim(project.Id, MarketingSite.ShortMaxLength);
            site.ProjectName = Trim(project.Name, MarketingSite.ShortMaxLength);
            site.ProjectOrganizationId = Trim(project.OrganizationId, MarketingSite.ShortMaxLength);
            site.SyncedDate = null;
            site.SyncError = null;
            site.SearchLatestDate = null;
            site.Highlights = null;
        }

        site.AppId = appId;
        site.Name = name.Trim();
        site.Url = OpenPanelRules.NormalizeSiteUrl(url) is { Length: > 0 } address ? address : null;

        try
        {
            if (site.Id == 0)
                await _siteRepository.AddAsync(site, cancellationToken);
            else
                await _siteRepository.UpdateAsync(site, cancellationToken);
        }
        catch (DbUpdateException)
        {
            // The same project was added at the same moment (unique key).
            return Response<MarketingSiteDto>.Error(null, MessageKey.MarketingSiteExists);
        }

        // The days of the project before belong to another site.
        if (moved && siteId != null)
            await _dayRepository.ExecuteDeleteAsync(d => d.SiteId == site.Id && d.OrganizationId == organizationId, cancellationToken: cancellationToken);

        await _auditTrail.WriteAsync(organizationId,
                                     AuditAction.MarketingSiteSaved,
                                     site.Id.ToString(CultureInfo.InvariantCulture),
                                     $"Marketing site {site.Name} saved with the OpenPanel project {site.ProjectName}.",
                                     details: new { site.Name, site.Url, site.AppId, site.ProjectId },
                                     cancellationToken: cancellationToken);

        if (moved)
            await EnqueueAsync([organizationId], cancellationToken);

        return Response<MarketingSiteDto>.Success(SiteDto(site, await BaseUrlAsync(organizationId, cancellationToken)));
    }

    /// <inheritdoc/>
    public async Task<Response<int>> RemoveSiteAsync(int organizationId, int siteId, CancellationToken cancellationToken)
    {
        var site = await _siteRepository.GetFirstOrDefaultAsync(s => s.Id == siteId && s.OrganizationId == organizationId, projection: s => new MarketingSite { Id = s.Id, Name = s.Name }, cancellationToken: cancellationToken);

        if (site == null)
            return Response<int>.Error(0, MessageKey.MarketingSiteNotFound);

        var removed = await _siteRepository.ExecuteDeleteAsync(s => s.Id == siteId && s.OrganizationId == organizationId, cancellationToken: cancellationToken);

        await _auditTrail.WriteAsync(organizationId, AuditAction.MarketingSiteRemoved, siteId.ToString(CultureInfo.InvariantCulture), $"Marketing site {site.Name} removed.", details: new { site.Name }, cancellationToken: cancellationToken);

        return Response<int>.Success(removed);
    }

    #endregion

    #region Figures

    /// <inheritdoc/>
    public async Task<Response<MarketingOverviewDto>> GetOverviewAsync(int organizationId, DateOnly? from, DateOnly? to, int? days, CancellationToken cancellationToken)
    {
        var rows = await RowsAsync(organizationId, from, to, days, cancellationToken);
        var apps = await _appRepository.GetAllAsync(a => a.OrganizationId == organizationId && a.HiddenDate == null,
                                                    projection: a => new App { Id = a.Id, Name = a.Name, IconUrl = a.IconUrl, DisplayOrder = a.DisplayOrder },
                                                    cancellationToken: cancellationToken);
        var baseUrl = await BaseUrlAsync(organizationId, cancellationToken);
        var overview = MarketingFigures.Overview(rows, apps.OrderBy(a => a.DisplayOrder ?? int.MaxValue).ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase), s => SiteDto(s, baseUrl));

        overview.HasConnection = baseUrl != null;

        return Response<MarketingOverviewDto>.Success(overview);
    }

    /// <inheritdoc/>
    public async Task<Response<MarketingProjectDetailDto>> GetProjectAsync(int organizationId, int? appId, int? siteId, DateOnly? from, DateOnly? to, int? days, CancellationToken cancellationToken)
    {
        var rows = await RowsAsync(organizationId, from, to, days, cancellationToken);
        var baseUrl = await BaseUrlAsync(organizationId, cancellationToken);

        if (appId == null)
        {
            var site = rows.Sites.FirstOrDefault(s => s.Id == siteId);

            return site == null
                ? Response<MarketingProjectDetailDto>.Error(null, MessageKey.MarketingSiteNotFound)
                : Response<MarketingProjectDetailDto>.Success(MarketingFigures.SiteDetail(rows, site, s => SiteDto(s, baseUrl)));
        }

        var app = await _appRepository.GetFirstOrDefaultAsync(a => a.Id == appId && a.OrganizationId == organizationId,
                                                              projection: a => new App { Id = a.Id, Name = a.Name, IconUrl = a.IconUrl },
                                                              cancellationToken: cancellationToken);

        return app == null
            ? Response<MarketingProjectDetailDto>.Error(null, MessageKey.AppNotFound)
            : Response<MarketingProjectDetailDto>.Success(MarketingFigures.AppDetail(rows, app, s => SiteDto(s, baseUrl)));
    }

    private async Task<MarketingRows> RowsAsync(int organizationId, DateOnly? from, DateOnly? to, int? days, CancellationToken cancellationToken)
    {
        var (start, end, previousStart, previousEnd) = RevenueRules.Period(Today(), from, to, days);
        var revenue = (await _revenueService.GetRevenueAsync(new RevenueFilter { OrganizationId = organizationId, From = start, To = end }, cancellationToken)).Data;
        var hasSource = (await _feedRepository.GetFirstOrDefaultAsync(f => f.OrganizationId == organizationId && f.Status == MetricFeedStatus.Active, projection: f => (int?)f.Id, cancellationToken: cancellationToken)).HasValue;
        var sites = await SitesAsync(organizationId, cancellationToken);
        var traffic = await _dayRepository.GetAllAsync(d => d.OrganizationId == organizationId && d.Date >= previousStart && d.Date <= end,
                                                       projection: d => new SiteTrafficDay
                                                       {
                                                           SiteId = d.SiteId,
                                                           Date = d.Date,
                                                           Visits = d.Visits,
                                                           PageViews = d.PageViews,
                                                           BounceRate = d.BounceRate,
                                                           VisitSeconds = d.VisitSeconds,
                                                           SearchClicks = d.SearchClicks,
                                                           SearchImpressions = d.SearchImpressions,
                                                           SearchPosition = d.SearchPosition,
                                                       },
                                                       cancellationToken: cancellationToken);
        var metrics = await _metricRepository.GetAllAsync(m => m.OrganizationId == organizationId && m.Date >= previousStart && m.Date <= end,
                                                          projection: m => new StoreMetric { Date = m.Date, PageViews = m.PageViews, Downloads = m.Downloads, StoreApp = new StoreApp { AppId = m.StoreApp.AppId } },
                                                          cancellationToken: cancellationToken);

        return new MarketingRows(start, end, previousStart, previousEnd, revenue, hasSource, sites, [.. traffic], [.. metrics]);
    }

    #endregion

    private Task<OpenPanelConnection> ConnectionAsync(int organizationId, CancellationToken cancellationToken)
        => _connectionRepository.GetFirstOrDefaultAsync(c => c.OrganizationId == organizationId, cancellationToken: cancellationToken);

    private async Task<bool> HasConnectionAsync(int organizationId, CancellationToken cancellationToken) => await BaseUrlAsync(organizationId, cancellationToken) != null;

    private Task<string> BaseUrlAsync(int organizationId, CancellationToken cancellationToken)
        => _connectionRepository.GetFirstOrDefaultAsync(c => c.OrganizationId == organizationId, projection: c => c.BaseUrl, cancellationToken: cancellationToken);

    private async Task<List<MarketingSite>> SitesAsync(int organizationId, CancellationToken cancellationToken)
        => [.. await _siteRepository.GetAllAsync(s => s.OrganizationId == organizationId, cancellationToken: cancellationToken)];

    private async Task<bool> AppExistsAsync(int organizationId, int appId, CancellationToken cancellationToken)
        => (await _appRepository.GetFirstOrDefaultAsync(a => a.Id == appId && a.OrganizationId == organizationId, projection: a => (int?)a.Id, cancellationToken: cancellationToken)).HasValue;

    private Task<List<long>> EnqueueAsync(IEnumerable<int> organizationIds, CancellationToken cancellationToken)
        => _storeJobQueue.EnqueueAsync([.. organizationIds.Select(o => new StoreJobRequest(o, StoreJobKind.SyncMarketing, null))], cancellationToken);

    /// <summary>
    /// The projects the saved client reaches, or the message key of why they cannot be listed; the answer is noted on the
    /// connection.
    /// </summary>
    private async Task<(List<OpenPanelProject> Projects, string Problem)> ProjectsAsync(int organizationId, CancellationToken cancellationToken)
    {
        var connection = await ConnectionAsync(organizationId, cancellationToken);

        if (connection == null)
            return (null, MessageKey.OpenPanelConnectionMissing);

        List<OpenPanelProject> projects = null;
        StoreCallException failure = null;

        try
        {
            projects = await _openPanel.ListProjectsAsync(Access(connection), cancellationToken);
        }
        catch (StoreCallException ex)
        {
            failure = ex;
        }

        Answered(connection, failure);
        await SaveAnswerAsync(connection, cancellationToken);

        return (projects, failure == null ? null : ProblemOf(failure));
    }

    /// <summary>
    /// Notes on the connection what OpenPanel answered to its client.
    /// </summary>
    private void Answered(OpenPanelConnection connection, StoreCallException failure)
    {
        connection.Status = failure == null ? ConnectionStatus.Verified : failure.StatusCode is 401 or 403 ? ConnectionStatus.Rejected : ConnectionStatus.Unreachable;
        connection.LastVerifyError = Trim(failure?.Message, OpenPanelConnection.ErrorMaxLength);

        if (failure == null)
            connection.LastVerifiedDate = _timeProvider.GetUtcNow().UtcDateTime;
    }

    /// <summary>
    /// Saves what OpenPanel answered, and only that: the client itself may have been replaced in the meantime.
    /// </summary>
    private async Task SaveAnswerAsync(OpenPanelConnection connection, CancellationToken cancellationToken)
    {
        try
        {
            await _connectionRepository.UpdateAsync(connection, cancellationToken, c => c.Status, c => c.LastVerifiedDate, c => c.LastVerifyError);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Removed while OpenPanel was asked.
        }
    }

    private static string ProblemOf(StoreCallException failure)
        => failure.StatusCode is 401 or 403 ? MessageKey.OpenPanelClientRejected : failure.Transient ? MessageKey.OpenPanelUnreachable : MessageKey.OpenPanelAddressInvalid;

    private OpenPanelAccess Access(OpenPanelConnection connection) => new(connection.BaseUrl, connection.ClientId, OpenSecret(connection));

    /// <summary>
    /// The client secret of a connection. One this server cannot open is reported like a refused client.
    /// </summary>
    private string OpenSecret(OpenPanelConnection connection)
    {
        try
        {
            return Encoding.UTF8.GetString(_secretProtector.Unprotect(new ProtectedSecret(connection.EncryptedSecret, connection.EncryptedDataKey, connection.KeyVersion), Context(connection.OrganizationId)));
        }
        catch (CryptographicException)
        {
            throw new StoreCallException("The saved client secret cannot be opened with this server's encryption key. Save the OpenPanel client again.", 401, false);
        }
    }

    private static string Context(int organizationId) => string.Create(CultureInfo.InvariantCulture, $"OpenPanelConnection:{organizationId}");

    private static OpenPanelConnectionDto ConnectionDto(OpenPanelConnection connection) => new()
    {
        BaseUrl = connection.BaseUrl,
        ClientId = connection.ClientId,
        Status = connection.Status,
        LastVerifiedDate = connection.LastVerifiedDate,
        LastVerifyError = connection.LastVerifyError,
    };

    private static MarketingSiteDto SiteDto(MarketingSite site, string baseUrl) => new()
    {
        Id = site.Id,
        AppId = site.AppId,
        Name = site.Name,
        Url = site.Url,
        ProjectId = site.ProjectId,
        ProjectName = site.ProjectName,
        DashboardUrl = OpenPanelRules.DashboardUrl(baseUrl, site.ProjectOrganizationId, site.ProjectId),
        SearchLatestDate = site.SearchLatestDate,
        SyncedDate = site.SyncedDate,
        SyncError = site.SyncError,
    };

    private DateOnly Today() => DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

    private static string Trim(string value, int max) => value == null || value.Length <= max ? value : value[..max];
}
