using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Domain.Events;

namespace Storeasy.Infrastructure.Events;

/// <summary>
/// Turns the releases Google Play lists for an app into version state changes (pure, unit tested).
/// </summary>
public static class PlayReleaseChanges
{
    /// <summary>
    /// The changes of one store record: every listed release with its state, a rejected release that a newer submitted one
    /// on the same track already replaced as <see cref="PlayReleaseStates.Superseded"/>, and the releases known before that
    /// Play no longer lists as superseded too (otherwise they would stay "in review" for ever). A release that is new and
    /// already superseded is left out.
    /// </summary>
    /// <param name="storeAppId"></param>
    /// <param name="tracks"></param>
    /// <param name="known">Version states of the record saved before.</param>
    /// <returns></returns>
    public static List<VersionStateChange> Of(int storeAppId, IReadOnlyList<PlayTrackReleases> tracks, IReadOnlyList<AppVersionState> known)
    {
        var knownIds = known.Select(k => k.ExternalVersionId).ToHashSet();

        // A release listed twice under one key (sent again with the same version code) counts by its newest attempt.
        var listed = tracks.SelectMany(t => t.Releases.Select(r => (Id: PlayReleaseStates.ExternalId(t.Track, r.VersionCodes, r.Name), Release: r)))
                           .Where(r => r.Id != null && r.Release.State != null)
                           .GroupBy(r => r.Id)
                           .Select(g => g.OrderBy(r => PlayReleaseStates.IsSubmitted(r.Release.State) ? 0 : r.Release.State == PlayReleaseStates.NotApproved ? 1 : 2).First())
                           .ToList();

        var submitted = listed.Where(r => PlayReleaseStates.IsSubmitted(r.Release.State)).Select(r => r.Id).ToList();
        var changes = new List<VersionStateChange>();

        foreach (var (id, release) in listed)
        {
            var superseded = release.State == PlayReleaseStates.NotApproved && submitted.Any(s => PlayReleaseStates.Closes(s, id));

            if (superseded && !knownIds.Contains(id))
                continue;

            var codes = string.Join(", ", release.VersionCodes);

            changes.Add(new VersionStateChange(storeAppId, id, string.IsNullOrWhiteSpace(release.Name) ? codes : release.Name, codes.Length == 0 ? null : codes, superseded ? PlayReleaseStates.Superseded : release.State, null));
        }

        var listedIds = listed.Select(r => r.Id).ToHashSet();
        var complete = tracks.Where(t => t.Releases.Count < PlayReleaseStates.MaxReleasesPerTrack).Select(t => t.Track).ToHashSet(StringComparer.OrdinalIgnoreCase);

        changes.AddRange(known.Where(k => k.State != PlayReleaseStates.Superseded && !listedIds.Contains(k.ExternalVersionId) && complete.Contains(PlayReleaseStates.TrackOf(k.ExternalVersionId) ?? string.Empty))
                              .Select(k => new VersionStateChange(storeAppId, k.ExternalVersionId, k.VersionString, k.BuildNumber, PlayReleaseStates.Superseded, null)));

        return changes;
    }
}
