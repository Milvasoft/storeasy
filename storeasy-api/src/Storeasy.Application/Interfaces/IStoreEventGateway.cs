namespace Storeasy.Application.Interfaces;

/// <summary>
/// Store calls of the events phase: App Store Connect webhook registrations (a webhook belongs to an app), App Store
/// version reads and Google Play release states. Failures throw <see cref="StoreCallException"/>; tests use a fake.
/// </summary>
public interface IStoreEventGateway
{
    /// <summary>
    /// Creates (or, when <paramref name="existingWebhookId"/> is given, updates) the webhook of one app and returns its id.
    /// </summary>
    /// <param name="secretJson"></param>
    /// <param name="appExternalId"></param>
    /// <param name="existingWebhookId"></param>
    /// <param name="registration"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<string> UpsertWebhookAsync(string secretJson, string appExternalId, string existingWebhookId, StoreWebhookRegistration registration, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a webhook; a webhook that is already gone is not an error.
    /// </summary>
    /// <param name="secretJson"></param>
    /// <param name="webhookId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task DeleteWebhookAsync(string secretJson, string webhookId, CancellationToken cancellationToken);

    /// <summary>
    /// Asks App Store Connect to send a test event (<c>webhookPingCreated</c>) to a webhook and returns the ping's id.
    /// </summary>
    /// <param name="secretJson"></param>
    /// <param name="webhookId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<string> PingWebhookAsync(string secretJson, string webhookId, CancellationToken cancellationToken);

    /// <summary>
    /// Reads one App Store version with its app and build.
    /// </summary>
    /// <param name="secretJson"></param>
    /// <param name="versionId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<StoreVersionRecord> GetVersionAsync(string secretJson, string versionId, CancellationToken cancellationToken);

    /// <summary>
    /// Lists the App Store versions of one app, newest first.
    /// </summary>
    /// <param name="secretJson"></param>
    /// <param name="appExternalId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<IReadOnlyList<StoreVersionRecord>> ListVersionsAsync(string secretJson, string appExternalId, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the releases of a Google Play app with their review state, per track. The releases are read outside edits; Play
    /// lists an app's tracks only inside one, so without <paramref name="tracks"/> an edit is opened for that single read and
    /// deleted again. A track Play does not know is left out of the answer.
    /// </summary>
    /// <param name="secretJson"></param>
    /// <param name="packageName"></param>
    /// <param name="tracks">Tracks to read; null for every track of the app, closed and form factor tracks included.</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<IReadOnlyList<PlayTrackReleases>> ListPlayReleasesAsync(string secretJson, string packageName, IReadOnlyList<string> tracks, CancellationToken cancellationToken);
}

/// <summary>
/// The releases of one Google Play track.
/// </summary>
/// <param name="Track">Track (production, internal, a closed track, tv:production...).</param>
/// <param name="Releases">Releases Play lists for it, at most 20; replaced releases are not among them.</param>
public sealed record PlayTrackReleases(string Track, IReadOnlyList<PlayReleaseRecord> Releases);

/// <summary>
/// A Google Play release with its review state. Play gives neither a date nor the reason of a rejection.
/// </summary>
/// <param name="Name">Release name.</param>
/// <param name="VersionCodes">Active version codes.</param>
/// <param name="State">Lifecycle state without its prefix (IN_REVIEW, NOT_APPROVED, PUBLISHED...); null when Play names none.</param>
public sealed record PlayReleaseRecord(string Name, IReadOnlyList<string> VersionCodes, string State);

/// <summary>
/// What a webhook registration asks the store for.
/// </summary>
/// <param name="Name">Name shown in App Store Connect.</param>
/// <param name="Url">storeasy's receiving address.</param>
/// <param name="Secret">HMAC secret.</param>
/// <param name="EventTypes">Event types.</param>
public sealed record StoreWebhookRegistration(string Name, string Url, string Secret, IReadOnlyList<string> EventTypes);

/// <summary>
/// An App Store version as the store reports it.
/// </summary>
/// <param name="Id">Version id.</param>
/// <param name="AppExternalId">App id.</param>
/// <param name="VersionString">User facing version.</param>
/// <param name="Platform">Platform (IOS, MAC_OS...).</param>
/// <param name="State">App version state (<c>appVersionState</c>, falling back to <c>appStoreState</c>).</param>
/// <param name="BuildNumber">Attached build number, if any.</param>
/// <param name="CreatedDate">UTC creation instant, if known.</param>
public sealed record StoreVersionRecord(string Id, string AppExternalId, string VersionString, string Platform, string State, string BuildNumber, DateTime? CreatedDate);
