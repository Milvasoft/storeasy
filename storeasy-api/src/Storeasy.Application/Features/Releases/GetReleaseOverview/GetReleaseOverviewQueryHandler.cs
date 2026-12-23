using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.ContentDtos;
using Storeasy.Application.Utils.Content;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Domain.Events;

namespace Storeasy.Application.Features.Releases.GetReleaseOverview;

/// <summary>
/// Handles <see cref="GetReleaseOverviewQuery"/>.
/// </summary>
/// <param name="contentService"></param>
/// <param name="versionStateRepository"></param>
public class GetReleaseOverviewQueryHandler(IStoreContentService contentService, IStoreasyRepositoryBase<AppVersionState> versionStateRepository) : IInterceptable, IQueryHandler<GetReleaseOverviewQuery, ReleaseOverviewDto>
{
    private readonly IStoreContentService _contentService = contentService;
    private readonly IStoreasyRepositoryBase<AppVersionState> _versionStateRepository = versionStateRepository;

    /// <inheritdoc/>
    public async Task<Response<ReleaseOverviewDto>> Handle(GetReleaseOverviewQuery request, CancellationToken cancellationToken)
    {
        var read = await _contentService.ReadStoreAppAsync(request.OrganizationId, request.StoreAppId, ContentParts.Release | ContentParts.Testers, cancellationToken);

        if (!read.IsSuccess)
            return read.Error<ReleaseOverviewDto>();

        // The review states come from the last release state sync; the edits API behind this read does not carry them.
        var lifecycle = read.App.Store != StoreKind.Google
            ? []
            : (await _versionStateRepository.GetAllAsync(s => s.StoreAppId == request.StoreAppId && s.OrganizationId == request.OrganizationId && s.State != PlayReleaseStates.Superseded,
                                                         projection: s => new AppVersionState { ExternalVersionId = s.ExternalVersionId, State = s.State },
                                                         cancellationToken: cancellationToken)).ToDictionary(s => s.ExternalVersionId, s => s.State);

        return Response<ReleaseOverviewDto>.Success(new ReleaseOverviewDto
        {
            StoreAppId = request.StoreAppId,
            Store = read.App.Store,
            Versions = [.. read.Snapshot.Versions.Select(v => new StoreVersionDto
            {
                VersionId = v.Id,
                VersionString = v.VersionString,
                Platform = v.Platform,
                State = v.State,
                ReleaseType = v.ReleaseType,
                EarliestReleaseDate = v.EarliestReleaseDate,
                BuildId = v.BuildId,
                BuildNumber = v.BuildNumber,
                PhasedRelease = v.PhasedReleaseState == null ? null : new PhasedReleaseDto { State = v.PhasedReleaseState, CurrentDayNumber = v.PhasedReleaseDay, StartDate = v.PhasedReleaseStartDate },
            })],
            Tracks = [.. read.Snapshot.Tracks.Select(t => new TrackDto
            {
                Track = t.Track,
                GoogleGroups = t.GoogleGroups,
                Releases = [.. t.Releases.Select(r => new TrackReleaseDto
                {
                    Name = r.Name,
                    VersionCodes = r.VersionCodes,
                    Status = r.Status,
                    LifecycleState = PlayReleaseStates.ExternalId(t.Track, r.VersionCodes, r.Name) is { } key ? lifecycle.GetValueOrDefault(key) : null,
                    UserFraction = r.UserFraction,
                    ReleaseNotes = r.ReleaseNotes,
                    Countries = r.Countries,
                    IncludeRestOfWorld = r.IncludeRestOfWorld,
                })],
            })],
        });
    }
}
