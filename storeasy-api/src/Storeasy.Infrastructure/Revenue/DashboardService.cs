using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Content;
using Storeasy.Domain.Eas;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Events;
using Storeasy.Domain.Feedback;
using Storeasy.Domain.Registries;
using Storeasy.Domain.Stores;

namespace Storeasy.Infrastructure.Revenue;

/// <summary>
/// <see cref="IDashboardService"/>: one read of every figure the dashboard shows. Revenue comes from the store sales
/// reports (<see cref="RevenueService"/>), downloads, page views and conversion from the store page metrics, ratings from the
/// synced reviews; RevenueCat is added as its own figures and never into the store revenue. "Needs attention" collects the
/// existing signals: open rejection cases, plans waiting for approval, expiring or refused credentials, failed jobs, open
/// package alerts and failed EAS builds.
/// </summary>
/// <param name="revenueService"></param>
/// <param name="appRepository"></param>
/// <param name="metricRepository"></param>
/// <param name="reviewRepository"></param>
/// <param name="versionRepository"></param>
/// <param name="rejectionRepository"></param>
/// <param name="planRepository"></param>
/// <param name="connectionRepository"></param>
/// <param name="jobRepository"></param>
/// <param name="alertRepository"></param>
/// <param name="easBuildRepository"></param>
/// <param name="feedRepository"></param>
/// <param name="timeProvider"></param>
public sealed class DashboardService(IRevenueService revenueService,
                                    IStoreasyRepositoryBase<App> appRepository,
                                    IStoreasyRepositoryBase<StoreMetric> metricRepository,
                                    IStoreasyRepositoryBase<StoreReview> reviewRepository,
                                    IStoreasyRepositoryBase<AppVersionState> versionRepository,
                                    IStoreasyRepositoryBase<RejectionCase> rejectionRepository,
                                    IStoreasyRepositoryBase<ChangePlan> planRepository,
                                    IStoreasyRepositoryBase<StoreConnection> connectionRepository,
                                    IStoreasyRepositoryBase<StoreJob> jobRepository,
                                    IStoreasyRepositoryBase<PackageAlert> alertRepository,
                                    IStoreasyRepositoryBase<EasBuild> easBuildRepository,
                                    IStoreasyRepositoryBase<RevenueFeed> feedRepository,
                                    TimeProvider timeProvider) : IDashboardService
{
    private const int _recentDays = 7;
    private const int _credentialWarningDays = 30;

    private readonly IRevenueService _revenueService = revenueService;
    private readonly IStoreasyRepositoryBase<App> _appRepository = appRepository;
    private readonly IStoreasyRepositoryBase<StoreMetric> _metricRepository = metricRepository;
    private readonly IStoreasyRepositoryBase<StoreReview> _reviewRepository = reviewRepository;
    private readonly IStoreasyRepositoryBase<AppVersionState> _versionRepository = versionRepository;
    private readonly IStoreasyRepositoryBase<RejectionCase> _rejectionRepository = rejectionRepository;
    private readonly IStoreasyRepositoryBase<ChangePlan> _planRepository = planRepository;
    private readonly IStoreasyRepositoryBase<StoreConnection> _connectionRepository = connectionRepository;
    private readonly IStoreasyRepositoryBase<StoreJob> _jobRepository = jobRepository;
    private readonly IStoreasyRepositoryBase<PackageAlert> _alertRepository = alertRepository;
    private readonly IStoreasyRepositoryBase<EasBuild> _easBuildRepository = easBuildRepository;
    private readonly IStoreasyRepositoryBase<RevenueFeed> _feedRepository = feedRepository;
    private readonly TimeProvider _timeProvider = timeProvider;

    /// <inheritdoc/>
    public async Task<Response<DashboardDto>> GetAsync(int organizationId, DateOnly? from, DateOnly? to, int? days, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var (start, end, previousStart, previousEnd) = RevenueRules.Period(DateOnly.FromDateTime(now), from, to, days);
        var revenue = (await _revenueService.GetRevenueAsync(new RevenueFilter { OrganizationId = organizationId, From = start, To = end }, cancellationToken)).Data;
        var apps = await _appRepository.GetAllAsync(a => a.OrganizationId == organizationId && a.HiddenDate == null,
                                                    projection: a => new App { Id = a.Id, Name = a.Name, IconUrl = a.IconUrl, DisplayOrder = a.DisplayOrder },
                                                    cancellationToken: cancellationToken);
        var metrics = await _metricRepository.GetAllAsync(m => m.OrganizationId == organizationId && m.Date >= previousStart && m.Date <= end,
                                                          projection: m => new StoreMetric { Date = m.Date, PageViews = m.PageViews, Downloads = m.Downloads, StoreApp = new StoreApp { AppId = m.StoreApp.AppId } },
                                                          cancellationToken: cancellationToken);
        var periodStart = previousStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var reviews = await _reviewRepository.GetAllAsync(r => r.OrganizationId == organizationId && r.ReviewDate >= periodStart,
                                                          projection: r => new StoreReview { AppId = r.AppId, Rating = r.Rating, ReviewDate = r.ReviewDate },
                                                          cancellationToken: cancellationToken);
        // Google Play keeps a state per track and release: only the production track is the app's version in the store.
        var versions = await _versionRepository.GetAllAsync(v => v.OrganizationId == organizationId
                                                                 && (v.Store != StoreKind.Google || (v.ExternalVersionId.StartsWith("production/") && v.State != PlayReleaseStates.Superseded)),
                                                            projection: v => new AppVersionState { AppId = v.AppId, StoreAppId = v.StoreAppId, Store = v.Store, VersionString = v.VersionString, State = v.State, ChangedDate = v.ChangedDate },
                                                            cancellationToken: cancellationToken);
        var hasSource = (await _feedRepository.GetFirstOrDefaultAsync(f => f.OrganizationId == organizationId && f.Status == MetricFeedStatus.Active, projection: f => (int?)f.Id, cancellationToken: cancellationToken)).HasValue;
        var dashboard = DashboardFigures.Build(start, end, previousStart, previousEnd, revenue, apps, metrics, reviews, versions);

        dashboard.HasRevenueSource = hasSource;
        dashboard.Attention = await AttentionAsync(organizationId, apps.ToDictionary(a => a.Id, a => a.Name), now, dashboard, cancellationToken);

        return Response<DashboardDto>.Success(dashboard);
    }

    private async Task<List<AttentionItemDto>> AttentionAsync(int organizationId, Dictionary<int, string> names, DateTime now, DashboardDto dashboard, CancellationToken cancellationToken)
    {
        var recent = now.AddDays(-_recentDays);
        var soon = now.AddDays(_credentialWarningDays);
        var rejections = await _rejectionRepository.GetAllAsync(r => r.OrganizationId == organizationId && r.State == RejectionState.Open,
                                                                projection: r => new RejectionCase { Id = r.Id, AppId = r.AppId, Store = r.Store, VersionString = r.VersionString, OpenedDate = r.OpenedDate },
                                                                cancellationToken: cancellationToken);
        var plans = await _planRepository.GetAllAsync(p => p.OrganizationId == organizationId && p.Status == ChangePlanStatus.Pending && p.ExpiryDate > now,
                                                      projection: p => new ChangePlan { Id = p.Id, AppId = p.AppId, Title = p.Title, ExpiryDate = p.ExpiryDate },
                                                      cancellationToken: cancellationToken);
        var connections = await _connectionRepository.GetAllAsync(c => c.OrganizationId == organizationId && ((c.SecretExpiryDate != null && c.SecretExpiryDate < soon) || c.Status == ConnectionStatus.Rejected),
                                                                  projection: c => new StoreConnection { Id = c.Id, Name = c.Name, Status = c.Status, SecretExpiryDate = c.SecretExpiryDate },
                                                                  cancellationToken: cancellationToken);
        var failedJobs = await _jobRepository.GetAllAsync(j => j.OrganizationId == organizationId && j.Status == StoreJobStatus.Failed && j.EndDate >= recent,
                                                          projection: j => new StoreJob { Id = j.Id, AppId = j.AppId, Store = j.Store, Kind = j.Kind, Error = j.Error, EndDate = j.EndDate },
                                                          cancellationToken: cancellationToken);
        var succeededJobs = await _jobRepository.GetAllAsync(j => j.OrganizationId == organizationId && j.Status == StoreJobStatus.Succeeded && j.EndDate >= recent,
                                                             projection: j => new StoreJob { AppId = j.AppId, Store = j.Store, Kind = j.Kind, EndDate = j.EndDate },
                                                             cancellationToken: cancellationToken);
        var jobs = DashboardFigures.StillFailing(failedJobs, succeededJobs, names);
        var packageAlerts = await _alertRepository.GetAllAsync(a => a.OrganizationId == organizationId && a.ResolvedDate == null,
                                                               projection: a => new PackageAlert { Id = a.Id, OpenedDate = a.OpenedDate },
                                                               cancellationToken: cancellationToken);
        var easBuilds = await _easBuildRepository.GetAllAsync(b => b.OrganizationId == organizationId && (b.Status == EasBuildStatus.Errored || b.Status == EasBuildStatus.NotStarted) && b.FinishedDate >= recent,
                                                              projection: b => new EasBuild { Id = b.Id, AppId = b.AppId, Platform = b.Platform, Profile = b.Profile, ErrorMessage = b.ErrorMessage, FinishedDate = b.FinishedDate },
                                                              cancellationToken: cancellationToken);

        foreach (var app in dashboard.Apps)
            app.OpenRejections = rejections.Count(r => r.AppId == app.AppId);

        return DashboardFigures.Attention(names, rejections, plans, connections, jobs, packageAlerts, easBuilds, now);
    }
}
