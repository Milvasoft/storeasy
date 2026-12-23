using Storeasy.Application.Dtos.ChromeDtos;
using Storeasy.Application.Dtos.EventDtos;
using Storeasy.Application.Dtos.FeedbackDtos;
using Storeasy.Application.Dtos.FirefoxDtos;
using Storeasy.Application.Dtos.MsStoreDtos;
using Storeasy.Application.Dtos.StoreJobDtos;
using Storeasy.Application.Dtos.StoreMetricDtos;
using Storeasy.Application.Dtos.TestFlightDtos;
using Storeasy.Application.Dtos.WingetDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Chrome;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Firefox;
using Storeasy.Domain.MsStore;
using Storeasy.Domain.Stores;
using Storeasy.Domain.Winget;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Storeasy.Infrastructure.Events;

/// <summary>
/// Queues the periodic store reads of the events phase as system jobs: version states per App Store and Google Play
/// connection, apps and builds per connection of those two stores, reviews and TestFlight per store record, and Microsoft Store syncs while a submission is pending. A target that already has a queued or running job of the same kind is skipped.
/// </summary>
/// <param name="connectionRepository"></param>
/// <param name="storeAppRepository"></param>
/// <param name="msSubmissionRepository"></param>
/// <param name="wingetPullRequestRepository"></param>
/// <param name="chromeItemRepository"></param>
/// <param name="firefoxAddonRepository"></param>
/// <param name="jobRepository"></param>
/// <param name="storeJobQueue"></param>
/// <param name="auditTrail"></param>
public sealed class ScheduledStoreSyncs(IStoreasyRepositoryBase<StoreConnection> connectionRepository,
                                        IStoreasyRepositoryBase<StoreApp> storeAppRepository,
                                        IStoreasyRepositoryBase<MsSubmission> msSubmissionRepository,
                                        IStoreasyRepositoryBase<WingetPullRequest> wingetPullRequestRepository,
                                        IStoreasyRepositoryBase<ChromeItem> chromeItemRepository,
                                        IStoreasyRepositoryBase<FirefoxAddon> firefoxAddonRepository,
                                        IStoreasyRepositoryBase<StoreJob> jobRepository,
                                        IStoreJobQueue storeJobQueue,
                                        IAuditTrail auditTrail)
{
    private readonly IStoreasyRepositoryBase<StoreConnection> _connectionRepository = connectionRepository;
    private readonly IStoreasyRepositoryBase<StoreApp> _storeAppRepository = storeAppRepository;
    private readonly IStoreasyRepositoryBase<MsSubmission> _msSubmissionRepository = msSubmissionRepository;
    private readonly IStoreasyRepositoryBase<WingetPullRequest> _wingetPullRequestRepository = wingetPullRequestRepository;
    private readonly IStoreasyRepositoryBase<ChromeItem> _chromeItemRepository = chromeItemRepository;
    private readonly IStoreasyRepositoryBase<FirefoxAddon> _firefoxAddonRepository = firefoxAddonRepository;
    private readonly IStoreasyRepositoryBase<StoreJob> _jobRepository = jobRepository;
    private readonly IStoreJobQueue _storeJobQueue = storeJobQueue;
    private readonly IAuditTrail _auditTrail = auditTrail;

    /// <summary>
    /// Queues a version state sync for every verified App Store Connect connection.
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns>Number of jobs queued.</returns>
    public Task<int> QueueVersionStateSyncsAsync(CancellationToken cancellationToken) => QueueVersionStatesAsync(StoreKind.Apple, cancellationToken);

    /// <summary>
    /// Queues a release state sync for every verified Google Play connection. Play has no notification for a rejection; each
    /// app costs a few calls plus one per track, so it runs less often than the App Store one.
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns>Number of jobs queued.</returns>
    public Task<int> QueuePlayReleaseSyncsAsync(CancellationToken cancellationToken) => QueueVersionStatesAsync(StoreKind.Google, cancellationToken);

    /// <summary>
    /// Queues an app sync (apps, builds, icons) for every verified App Store Connect and Google Play connection. The other
    /// stores have a sync job and schedule of their own. A Google Play connection waits for the next run while a package or a
    /// change plan of its organization is being written: the sync opens Play edits, and a new edit of the same account
    /// invalidates the open one.
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns>Number of jobs queued.</returns>
    public async Task<int> QueueAppSyncsAsync(CancellationToken cancellationToken)
    {
        var connections = await _connectionRepository.GetAllAsync(c => (c.Store == StoreKind.Apple || c.Store == StoreKind.Google) && c.Status == ConnectionStatus.Verified,
                                                                  projection: c => new StoreConnection { Id = c.Id, OrganizationId = c.OrganizationId, Store = c.Store },
                                                                  cancellationToken: cancellationToken);

        var writing = (await _jobRepository.GetAllAsync(j => (j.Kind == StoreJobKind.ProcessArtifact || j.Kind == StoreJobKind.ApplyChangePlan)
                                                             && (j.Status == StoreJobStatus.Queued || j.Status == StoreJobStatus.Running),
                                                        projection: j => new StoreJob { OrganizationId = j.OrganizationId },
                                                        cancellationToken: cancellationToken)).Select(j => j.OrganizationId).ToHashSet();

        return await QueueAsync(StoreJobKind.SyncApps, [.. connections.Where(c => c.Store != StoreKind.Google || !writing.Contains(c.OrganizationId)).Select(c => new StoreJobRequest(c.OrganizationId, StoreJobKind.SyncApps, new SyncAppsPayload(c.Id), c.Store))], cancellationToken);
    }

    /// <summary>
    /// Queues a Microsoft Store sync for every verified Partner Center connection with a pending submission. Partner Center
    /// sends no notifications, so certification, publishing and a manual "Publish now" are only seen by reading again.
    /// </summary>
    public async Task<int> QueueMsSyncsAsync(CancellationToken cancellationToken)
    {
        var connectionIds = (await _msSubmissionRepository.GetAllAsync(s => s.IsPending
                                                                           && s.StoreApp.StoreConnectionId != null
                                                                           && !s.StoreApp.App.IsDeleted
                                                                           && s.StoreApp.StoreConnection.Status == ConnectionStatus.Verified,
                                                                      projection: s => new MsSubmission { OrganizationId = s.OrganizationId, StoreApp = new StoreApp { StoreConnectionId = s.StoreApp.StoreConnectionId } },
                                                                      cancellationToken: cancellationToken)).Select(s => (s.OrganizationId, ConnectionId: s.StoreApp.StoreConnectionId.Value))
                                                                                                            .Distinct()
                                                                                                            .ToList();

        return await QueueAsync(StoreJobKind.MsSync, [.. connectionIds.Select(c => new StoreJobRequest(c.OrganizationId, StoreJobKind.MsSync, new MsSyncPayload(c.ConnectionId), StoreKind.Microsoft))], cancellationToken);
    }

    /// <summary>
    /// Queues a winget sync (open pull requests only) for every verified winget connection with an open pull request.
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns>Number of jobs queued.</returns>
    public async Task<int> QueueWingetSyncsAsync(CancellationToken cancellationToken)
    {
        var connectionIds = (await _wingetPullRequestRepository.GetAllAsync(p => p.IsOpen
                                                                                && p.StoreApp.StoreConnectionId != null
                                                                                && !p.StoreApp.App.IsDeleted
                                                                                && p.StoreApp.StoreConnection.Status == ConnectionStatus.Verified,
                                                                           projection: p => new WingetPullRequest { OrganizationId = p.OrganizationId, StoreApp = new StoreApp { StoreConnectionId = p.StoreApp.StoreConnectionId } },
                                                                           cancellationToken: cancellationToken)).Select(p => (p.OrganizationId, ConnectionId: p.StoreApp.StoreConnectionId.Value))
                                                                                                                 .Distinct()
                                                                                                                 .ToList();

        return await QueueAsync(StoreJobKind.WingetSync, [.. connectionIds.Select(c => new StoreJobRequest(c.OrganizationId, StoreJobKind.WingetSync, new WingetSyncPayload(c.ConnectionId, null, true), StoreKind.Winget))], cancellationToken);
    }

    /// <summary>
    /// Queues a Chrome Web Store sync (pending items only) for every verified Chrome connection with an item in review or an
    /// upload in progress.
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns>Number of jobs queued.</returns>
    public async Task<int> QueueChromeSyncsAsync(CancellationToken cancellationToken)
    {
        var connectionIds = (await _chromeItemRepository.GetAllAsync(i => i.IsPending
                                                                          && i.StoreApp.StoreConnectionId != null
                                                                          && !i.StoreApp.App.IsDeleted
                                                                          && i.StoreApp.StoreConnection.Status == ConnectionStatus.Verified,
                                                                     projection: i => new ChromeItem { OrganizationId = i.OrganizationId, StoreApp = new StoreApp { StoreConnectionId = i.StoreApp.StoreConnectionId } },
                                                                     cancellationToken: cancellationToken)).Select(i => (i.OrganizationId, ConnectionId: i.StoreApp.StoreConnectionId.Value))
                                                                                                           .Distinct()
                                                                                                           .ToList();

        return await QueueAsync(StoreJobKind.ChromeSync, [.. connectionIds.Select(c => new StoreJobRequest(c.OrganizationId, StoreJobKind.ChromeSync, new ChromeSyncPayload(c.ConnectionId, null, true), StoreKind.Chrome))], cancellationToken);
    }

    /// <summary>
    /// Queues a Firefox Add-ons sync (pending add-ons only) for every verified Firefox connection with a version awaiting
    /// review.
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns>Number of jobs queued.</returns>
    public async Task<int> QueueFirefoxSyncsAsync(CancellationToken cancellationToken)
    {
        var connectionIds = (await _firefoxAddonRepository.GetAllAsync(a => a.IsPending
                                                                            && a.StoreApp.StoreConnectionId != null
                                                                            && !a.StoreApp.App.IsDeleted
                                                                            && a.StoreApp.StoreConnection.Status == ConnectionStatus.Verified,
                                                                       projection: a => new FirefoxAddon { OrganizationId = a.OrganizationId, StoreApp = new StoreApp { StoreConnectionId = a.StoreApp.StoreConnectionId } },
                                                                       cancellationToken: cancellationToken)).Select(a => (a.OrganizationId, ConnectionId: a.StoreApp.StoreConnectionId.Value))
                                                                                                             .Distinct()
                                                                                                             .ToList();

        return await QueueAsync(StoreJobKind.FirefoxSync, [.. connectionIds.Select(c => new StoreJobRequest(c.OrganizationId, StoreJobKind.FirefoxSync, new FirefoxSyncPayload(c.ConnectionId, null, true), StoreKind.Firefox))], cancellationToken);
    }

    /// <summary>
    /// Queues a review sync for every record with a connection in a store with reviews (StoreChannels.HasReviews).
    /// </summary>
    public async Task<int> QueueReviewSyncsAsync(CancellationToken cancellationToken)
    {
        var records = (await RecordsAsync(false, cancellationToken)).Where(r => StoreChannels.HasReviews(r.Store)).ToList();

        return await QueueAsync(StoreJobKind.SyncReviews, [.. records.Select(r => new StoreJobRequest(r.OrganizationId, StoreJobKind.SyncReviews, new SyncReviewsPayload(r.Id), r.Store, r.AppId))], cancellationToken);
    }

    /// <summary>
    /// Queues a TestFlight sync for every App Store record with a connection.
    /// </summary>
    public async Task<int> QueueTestFlightSyncsAsync(CancellationToken cancellationToken)
    {
        var records = await RecordsAsync(true, cancellationToken);

        return await QueueAsync(StoreJobKind.SyncTestFlight, [.. records.Select(r => new StoreJobRequest(r.OrganizationId, StoreJobKind.SyncTestFlight, new SyncTestFlightPayload(r.Id), StoreKind.Apple, r.AppId))], cancellationToken);
    }

    /// <summary>
    /// Queues a store page metrics sync for every store record (all three stores) with a verified connection.
    /// </summary>
    public async Task<int> QueueStoreMetricSyncsAsync(CancellationToken cancellationToken)
    {
        var records = await _storeAppRepository.GetAllAsync(s => s.StoreConnectionId != null
                                                                  && !s.App.IsDeleted
                                                                  && s.StoreConnection.Status == ConnectionStatus.Verified,
                                                             projection: s => new StoreApp { Id = s.Id, OrganizationId = s.OrganizationId, AppId = s.AppId, Store = s.Store },
                                                             cancellationToken: cancellationToken);

        // Channels without store page metrics (winget) are left out (StoreChannels.HasMetrics).
        return await QueueAsync(StoreJobKind.SyncStoreMetrics, [.. records.Where(r => StoreChannels.HasMetrics(r.Store)).Select(r => new StoreJobRequest(r.OrganizationId, StoreJobKind.SyncStoreMetrics, new SyncStoreMetricsPayload(r.Id), r.Store, r.AppId))], cancellationToken);
    }

    private async Task<int> QueueVersionStatesAsync(StoreKind store, CancellationToken cancellationToken)
    {
        var connections = await _connectionRepository.GetAllAsync(c => c.Store == store && c.Status == ConnectionStatus.Verified,
                                                                  projection: c => new StoreConnection { Id = c.Id, OrganizationId = c.OrganizationId },
                                                                  cancellationToken: cancellationToken);

        return await QueueAsync(StoreJobKind.SyncVersionStates, [.. connections.Select(c => new StoreJobRequest(c.OrganizationId, StoreJobKind.SyncVersionStates, new SyncVersionStatesPayload(c.Id), store))], cancellationToken);
    }

    private Task<List<StoreApp>> RecordsAsync(bool appleOnly, CancellationToken cancellationToken)
        => _storeAppRepository.GetAllAsync(s => (s.Store == StoreKind.Apple || !appleOnly)
                                                && s.StoreConnectionId != null
                                                && !s.App.IsDeleted
                                                && s.StoreConnection.Status == ConnectionStatus.Verified,
                                           projection: s => new StoreApp { Id = s.Id, OrganizationId = s.OrganizationId, AppId = s.AppId, Store = s.Store },
                                           cancellationToken: cancellationToken);

    private async Task<int> QueueAsync(StoreJobKind kind, List<StoreJobRequest> requests, CancellationToken cancellationToken)
    {
        if (requests.Count == 0)
            return 0;

        var pending = (await _jobRepository.GetAllAsync(j => j.Kind == kind && (j.Status == StoreJobStatus.Queued || j.Status == StoreJobStatus.Running),
                                                        projection: j => new StoreJob { OrganizationId = j.OrganizationId, Payload = j.Payload },
                                                        cancellationToken: cancellationToken)).ToLookup(j => j.OrganizationId, j => JsonNode.Parse(j.Payload ?? "null"));

        // PostgreSQL rewrites jsonb text (spaces, key order), so the payloads are compared as JSON and not as text.
        var missing = requests.Where(r => !pending[r.OrganizationId].Any(p => JsonNode.DeepEquals(p, JsonSerializer.SerializeToNode(r.Payload)))).ToList();

        if (missing.Count == 0)
            return 0;

        _auditTrail.Channel = ActionChannel.System;

        await _storeJobQueue.EnqueueAsync(missing, cancellationToken);

        return missing.Count;
    }
}
