namespace Storeasy.Application.Utils.Helpers;

/// <summary>
/// The version states of each store in the rejection flow's terms: which one is a rejection, which one means the version is
/// with the reviewers (again) or past them, and which open rejection that settles. App Store:
/// <see cref="AppStoreVersionStates"/>; Google Play: <see cref="PlayReleaseStates"/>.
/// </summary>
public static class StoreVersionStates
{
    /// <summary>
    /// The rejection kind a state means, or null when it is not a rejection.
    /// </summary>
    public static RejectionKind? RejectionOf(StoreKind store, string state)
        => store == StoreKind.Google ? PlayReleaseStates.RejectionOf(state) : AppStoreVersionStates.RejectionOf(state);

    /// <summary>
    /// Whether the version is with the reviewers or past them.
    /// </summary>
    public static bool IsSubmitted(StoreKind store, string state)
        => store == StoreKind.Google ? PlayReleaseStates.IsSubmitted(state) : AppStoreVersionStates.IsSubmitted(state);

    /// <summary>
    /// Whether the state proves the version was sent to review. A published Play release does not: internal testing releases
    /// are published without one.
    /// </summary>
    public static bool ReachedReview(StoreKind store, string state)
        => RejectionOf(store, state).HasValue || (IsSubmitted(store, state) && !(store == StoreKind.Google && state == PlayReleaseStates.Published));

    /// <summary>
    /// Whether a submitted version closes the open rejection case of <paramref name="rejectedExternalId"/> of the same store
    /// record. App Store: always (an app has one version in review). Google Play: per track and release.
    /// </summary>
    public static bool Closes(StoreKind store, string submittedExternalId, string rejectedExternalId)
        => store != StoreKind.Google || PlayReleaseStates.Closes(submittedExternalId, rejectedExternalId);

    /// <summary>
    /// The version as a person recognizes it in a message: for Google Play with its version codes and track.
    /// </summary>
    public static string Label(StoreKind store, string externalVersionId, string versionString, string buildNumber)
    {
        var track = store == StoreKind.Google ? PlayReleaseStates.TrackOf(externalVersionId) : null;

        if (track == null)
            return versionString;

        return string.IsNullOrEmpty(buildNumber) || buildNumber == versionString ? $"{versionString} ({track})" : $"{versionString} ({buildNumber}, {track})";
    }

    /// <summary>
    /// Play track of a version or rejection case; null for other stores and for a case opened by hand.
    /// </summary>
    public static string TrackOf(StoreKind store, string externalVersionId) => store == StoreKind.Google ? PlayReleaseStates.TrackOf(externalVersionId) : null;
}
