using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Infrastructure.Stores;
using System.Net;
using System.Text.Json;

namespace Storeasy.Infrastructure.StoreClients;

/// <summary>
/// The Google Play side of <see cref="IStoreEventGateway"/>: release states per track
/// (<c>applications.tracks.releases.list</c>).
/// </summary>
public sealed partial class StoreEventsGateway
{
    /// <inheritdoc/>
    public async Task<IReadOnlyList<PlayTrackReleases>> ListPlayReleasesAsync(string secretJson, string packageName, IReadOnlyList<string> tracks, CancellationToken cancellationToken)
    {
        var token = await _client.GoogleTokenAsync(secretJson, cancellationToken);
        var app = $"{StoreGateway.GoogleBaseUrl}/applications/{Uri.EscapeDataString(packageName)}";
        var result = new List<PlayTrackReleases>();

        foreach (var track in tracks ?? await ListPlayTracksAsync(app, token, cancellationToken))
        {
            try
            {
                var root = await _client.JsonAsync(HttpMethod.Get, $"{app}/tracks/{Uri.EscapeDataString(track)}/releases", token, null, cancellationToken);

                result.Add(new PlayTrackReleases(track, [.. StoreApiClient.Items(root, "releases").Select(ParsePlayRelease)]));
            }
            catch (StoreCallException ex) when (ex.StatusCode is (int)HttpStatusCode.NotFound or (int)HttpStatusCode.BadRequest)
            {
                // The app has no such track (any more); the other tracks are still read.
            }
        }

        return result;
    }

    /// <summary>
    /// Maps a <c>ReleaseSummary</c>.
    /// </summary>
    public static PlayReleaseRecord ParsePlayRelease(JsonElement release)
        => new(StoreApiClient.Text(release, "releaseName"),
               [.. StoreApiClient.Items(release, "activeArtifacts").Select(a => StoreApiClient.Child(a, "versionCode")).Where(c => c.ValueKind is JsonValueKind.Number or JsonValueKind.String).Select(c => c.ToString())],
               PlayReleaseStates.Normalize(StoreApiClient.Text(release, "releaseLifecycleState")));

    private async Task<List<string>> ListPlayTracksAsync(string app, string token, CancellationToken cancellationToken)
    {
        var edit = await _client.JsonAsync(HttpMethod.Post, $"{app}/edits", token, new { }, cancellationToken);
        var editId = StoreApiClient.Text(edit, "id") ?? throw new StoreCallException("The edit response has no id.", null, false);

        try
        {
            var root = await _client.JsonAsync(HttpMethod.Get, $"{app}/edits/{Uri.EscapeDataString(editId)}/tracks", token, null, cancellationToken);

            return [.. StoreApiClient.Items(root, "tracks").Select(t => StoreApiClient.Text(t, "track")).Where(t => !string.IsNullOrEmpty(t))];
        }
        finally
        {
            await DeletePlayEditAsync($"{app}/edits/{Uri.EscapeDataString(editId)}", token);
        }
    }

    /// <summary>
    /// Deletes the edit whatever happened to the read, even when the job was cancelled. A failure is not worth losing the
    /// read for: an edit that was never committed changes nothing and expires on its own.
    /// </summary>
    private async Task DeletePlayEditAsync(string url, string token)
    {
        try
        {
            await _client.JsonAsync(HttpMethod.Delete, url, token, null, CancellationToken.None);
        }
        catch (StoreCallException)
        {
            // Expires on its own.
        }
    }
}
