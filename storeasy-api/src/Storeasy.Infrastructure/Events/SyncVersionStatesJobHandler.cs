using Storeasy.Application.Dtos.EventDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Events;
using Storeasy.Domain.Stores;
using System.Net;

namespace Storeasy.Infrastructure.Events;

/// <summary>
/// The <see cref="StoreJobKind.SyncVersionStates"/> job: reads the review states of every record of one App Store Connect or
/// Google Play connection and applies them, so a rejection is caught even when no webhook arrived (Google Play sends none).
/// App Store: the newest versions of each record. Google Play: the releases of every track; an app Play refuses or that
/// fails is skipped and the others are still applied.
/// </summary>
/// <param name="storeAppRepository"></param>
/// <param name="stateRepository"></param>
/// <param name="jobRepository"></param>
/// <param name="gateway"></param>
/// <param name="tracker"></param>
public sealed class SyncVersionStatesJobHandler(IStoreasyRepositoryBase<StoreApp> storeAppRepository,
                                                IStoreasyRepositoryBase<AppVersionState> stateRepository,
                                                IStoreasyRepositoryBase<StoreJob> jobRepository,
                                                IStoreEventGateway gateway,
                                                IVersionStateTracker tracker) : IStoreJobHandler
{
    private const int _versionsPerApp = 5;

    private readonly IStoreasyRepositoryBase<StoreApp> _storeAppRepository = storeAppRepository;
    private readonly IStoreasyRepositoryBase<AppVersionState> _stateRepository = stateRepository;
    private readonly IStoreasyRepositoryBase<StoreJob> _jobRepository = jobRepository;
    private readonly IStoreEventGateway _gateway = gateway;
    private readonly IVersionStateTracker _tracker = tracker;

    /// <inheritdoc/>
    public StoreJobKind Kind => StoreJobKind.SyncVersionStates;

    /// <inheritdoc/>
    public async Task<StoreJobOutcome> ExecuteAsync(IStoreJobContext context, CancellationToken cancellationToken)
    {
        var payload = context.GetPayload<SyncVersionStatesPayload>() ?? throw new StoreJobException("The job has no connection.", transient: false);
        var connection = await context.OpenConnectionAsync(payload.ConnectionId, cancellationToken) ?? throw new StoreJobException("The store connection was removed.", transient: false);

        if (connection.Store is not (StoreKind.Apple or StoreKind.Google))
            throw new StoreJobException("Version states are read from App Store Connect and Google Play only.", transient: false);

        var records = await _storeAppRepository.GetAllAsync(s => s.OrganizationId == context.OrganizationId && s.Store == connection.Store && s.StoreConnectionId == connection.Id && !s.App.IsDeleted,
                                                            projection: s => new StoreApp { Id = s.Id, AppId = s.AppId, ExternalId = s.ExternalId },
                                                            cancellationToken: cancellationToken);

        var step = await context.BeginStepAsync("versions.list", StepDirection.Outbound, total: records.Count, cancellationToken: cancellationToken);
        var (changes, skipped, error) = connection.Store == StoreKind.Google
            ? await ReadPlayAsync(context, connection, records, step, cancellationToken)
            : (await ReadAppStoreAsync(context, connection, records, step, cancellationToken), [], null);
        var skippedNote = skipped.Count == 0 ? string.Empty : $" Skipped: {string.Join("; ", skipped)}";

        await context.EndStepAsync(step, error == null ? StoreJobStepStatus.Succeeded : StoreJobStepStatus.Failed, $"{changes.Count} versions.{skippedNote}", cancellationToken);

        var applyStep = await context.BeginStepAsync("states.apply", StepDirection.Internal, cancellationToken: cancellationToken);
        var outcomes = await _tracker.ApplyAsync(context.OrganizationId, changes, RejectionSource.Sync, cancellationToken);
        var opened = outcomes.Count(o => o.OpenedCaseId.HasValue);

        await context.EndStepAsync(applyStep, StoreJobStepStatus.Succeeded, $"{outcomes.Count(o => o.Changed)} changed, {opened} rejection cases opened.", cancellationToken);

        // What could be read is applied first; the failure is reported (and retried when it is transient) after it.
        if (error != null)
            throw error;

        return new StoreJobOutcome($"{changes.Count} versions read; {outcomes.Count(o => o.Changed)} changed, {opened} rejection cases opened.{skippedNote}", new { Versions = changes.Count, Changed = outcomes.Count(o => o.Changed), Opened = opened, Skipped = skipped });
    }

    private async Task<List<VersionStateChange>> ReadAppStoreAsync(IStoreJobContext context, OpenedStoreConnection connection, List<StoreApp> records, int step, CancellationToken cancellationToken)
    {
        var changes = new List<VersionStateChange>();

        for (var i = 0; i < records.Count; i++)
        {
            var versions = await _gateway.ListVersionsAsync(connection.SecretJson, records[i].ExternalId, cancellationToken);
            var record = records[i];

            changes.AddRange(versions.Take(_versionsPerApp).Select(v => new VersionStateChange(record.Id, v.Id, v.VersionString, v.BuildNumber, v.State, null)));

            await context.ReportProgressAsync(step, i + 1, cancellationToken);
        }

        return changes;
    }

    /// <summary>
    /// Reads the releases of every Play app. Listing an app's tracks opens an edit, which could get in the way of an upload or
    /// a change plan storeasy is writing to the same app: such an app is read on the tracks already known. A 403 or 404 skips
    /// the app; another failure is returned after the remaining apps were read, except a rate limit, which stops the reading.
    /// </summary>
    private async Task<(List<VersionStateChange> Changes, List<string> Skipped, StoreCallException Error)> ReadPlayAsync(IStoreJobContext context, OpenedStoreConnection connection, List<StoreApp> records, int step, CancellationToken cancellationToken)
    {
        var recordIds = records.Select(r => r.Id).ToList();

        var known = (await _stateRepository.GetAllAsync(s => recordIds.Contains(s.StoreAppId) && s.OrganizationId == context.OrganizationId,
                                                        projection: s => new AppVersionState { StoreAppId = s.StoreAppId, ExternalVersionId = s.ExternalVersionId, VersionString = s.VersionString, BuildNumber = s.BuildNumber, State = s.State },
                                                        cancellationToken: cancellationToken)).ToLookup(s => s.StoreAppId);

        var writing = (await _jobRepository.GetAllAsync(j => j.OrganizationId == context.OrganizationId
                                                             && j.AppId != null
                                                             && (j.Kind == StoreJobKind.ProcessArtifact || j.Kind == StoreJobKind.ApplyChangePlan)
                                                             && (j.Status == StoreJobStatus.Queued || j.Status == StoreJobStatus.Running),
                                                        projection: j => new StoreJob { AppId = j.AppId },
                                                        cancellationToken: cancellationToken)).Select(j => j.AppId.Value).ToHashSet();

        var changes = new List<VersionStateChange>();
        var skipped = new List<string>();
        StoreCallException error = null;

        for (var i = 0; i < records.Count; i++)
        {
            var record = records[i];
            var saved = known[record.Id].ToList();

            try
            {
                List<string> tracks = writing.Contains(record.AppId)
                    ? [.. saved.Select(s => PlayReleaseStates.TrackOf(s.ExternalVersionId)).Where(t => t != null).Concat(PlayReleaseStates.DefaultTracks).Distinct(StringComparer.OrdinalIgnoreCase)]
                    : null;

                changes.AddRange(PlayReleaseChanges.Of(record.Id, await _gateway.ListPlayReleasesAsync(connection.SecretJson, record.ExternalId, tracks, cancellationToken), saved));
            }
            catch (StoreCallException ex)
            {
                skipped.Add($"{record.ExternalId}: {ex.Message}");

                if (ex.StatusCode is not ((int)HttpStatusCode.Forbidden or (int)HttpStatusCode.NotFound))
                    error ??= ex;

                if (ex.StatusCode == (int)HttpStatusCode.TooManyRequests)
                    break;
            }

            await context.ReportProgressAsync(step, i + 1, cancellationToken);
        }

        return (changes, skipped, error);
    }
}
