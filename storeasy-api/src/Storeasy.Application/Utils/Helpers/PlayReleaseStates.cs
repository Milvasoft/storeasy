using System.Globalization;

namespace Storeasy.Application.Utils.Helpers;

/// <summary>
/// Google Play release states that matter to the rejection flow (<c>releaseLifecycleState</c> of
/// <c>applications.tracks.releases.list</c>, kept without its prefix), and the key a release is tracked by. Play reviews a
/// release per track, so the same version code can be rejected on <c>tv:production</c> and live on <c>production</c>: the
/// key is the track with the release's highest version code. Play gives no reason for a rejection.
/// </summary>
public static class PlayReleaseStates
{
    /// <summary>
    /// The review ended without an approval.
    /// </summary>
    public const string NotApproved = "NOT_APPROVED";

    /// <summary>
    /// With Google's reviewers.
    /// </summary>
    public const string InReview = "IN_REVIEW";

    /// <summary>
    /// Approved, waiting to be published by hand (managed publishing).
    /// </summary>
    public const string ApprovedNotPublished = "APPROVED_NOT_PUBLISHED";

    /// <summary>
    /// Available on the track.
    /// </summary>
    public const string Published = "PUBLISHED";

    /// <summary>
    /// Still a draft.
    /// </summary>
    public const string Draft = "DRAFT";

    /// <summary>
    /// storeasy's own state for a release Play no longer lists on its track, or a rejected one a newer release replaced.
    /// </summary>
    public const string Superseded = "SUPERSEDED";

    /// <summary>
    /// Most releases Play lists per track; a longer history is cut, so a missing release proves nothing then.
    /// </summary>
    public const int MaxReleasesPerTrack = 20;

    /// <summary>
    /// Tracks every Play app has; read when the app's own tracks cannot be listed.
    /// </summary>
    public static IReadOnlyList<string> DefaultTracks { get; } = ["production", "beta", "alpha", "internal"];

    private const string _statePrefix = "RELEASE_LIFECYCLE_STATE_";
    private const int _externalIdMaxLength = 100;

    /// <summary>
    /// The state without the API's prefix; null for a missing or unspecified one.
    /// </summary>
    public static string Normalize(string lifecycleState)
    {
        var state = lifecycleState?.StartsWith(_statePrefix, StringComparison.OrdinalIgnoreCase) == true ? lifecycleState[_statePrefix.Length..] : lifecycleState;

        return string.IsNullOrWhiteSpace(state) || state.Equals("UNSPECIFIED", StringComparison.OrdinalIgnoreCase) ? null : state.ToUpperInvariant();
    }

    /// <summary>
    /// The rejection kind a state means, or null when it is not a rejection.
    /// </summary>
    public static RejectionKind? RejectionOf(string state) => state == NotApproved ? RejectionKind.Rejected : null;

    /// <summary>
    /// Whether the release is with Google's reviewers or past them.
    /// </summary>
    public static bool IsSubmitted(string state) => state is InReview or ApprovedNotPublished or Published;

    /// <summary>
    /// Key of a release: <c>{track}/{highest version code}</c>, or the release name when it has no version code; null when
    /// it has neither.
    /// </summary>
    public static string ExternalId(string track, IEnumerable<string> versionCodes, string name)
    {
        var codes = (versionCodes ?? []).Select(ParseCode).Where(c => c.HasValue).Select(c => c.Value).ToList();
        var key = codes.Count > 0 ? codes.Max().ToString(CultureInfo.InvariantCulture) : string.IsNullOrWhiteSpace(name) ? null : $"name:{name.Replace('/', '-')}";

        if (key == null || string.IsNullOrWhiteSpace(track))
            return null;

        if (key.Length > _externalIdMaxLength / 2)
            key = key[..(_externalIdMaxLength / 2)];

        var room = _externalIdMaxLength - key.Length - 1;

        return $"{(track.Length > room ? track[..room] : track)}/{key}";
    }

    /// <summary>
    /// Track of a release key; null for an id without one (a case opened by hand).
    /// </summary>
    public static string TrackOf(string externalId)
    {
        var index = externalId?.LastIndexOf('/') ?? -1;

        return index > 0 ? externalId[..index] : null;
    }

    /// <summary>
    /// Highest version code of a release key, if it has one.
    /// </summary>
    public static long? CodeOf(string externalId)
    {
        var index = externalId?.LastIndexOf('/') ?? -1;

        return index > 0 ? ParseCode(externalId[(index + 1)..]) : null;
    }

    /// <summary>
    /// Whether a submitted release closes the rejection of another one: the same release (sent again) or a newer one, on the
    /// same track. An older release that is still live never does, and neither does another track.
    /// </summary>
    public static bool Closes(string submittedExternalId, string rejectedExternalId)
    {
        var track = TrackOf(submittedExternalId);

        if (track == null || !string.Equals(track, TrackOf(rejectedExternalId), StringComparison.OrdinalIgnoreCase))
            return false;

        return submittedExternalId == rejectedExternalId || CodeOf(submittedExternalId) >= CodeOf(rejectedExternalId);
    }

    /// <summary>
    /// Order of an app's releases when only one can be shown: a rejection first, then a review, then the others; a
    /// production track before a testing track in the same state.
    /// </summary>
    public static int DisplayOrder(string state, string externalId)
    {
        var rank = state switch
        {
            NotApproved => 0,
            InReview => 1,
            ApprovedNotPublished => 2,
            Published => 3,
            Superseded => 5,
            _ => 4,
        };

        return rank * 2 + (TrackOf(externalId)?.EndsWith("production", StringComparison.OrdinalIgnoreCase) == true ? 0 : 1);
    }

    private static long? ParseCode(string value) => long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var code) ? code : null;
}
