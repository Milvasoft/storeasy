using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Infrastructure.Intake.Packages;
using Storeasy.Infrastructure.StoreClients;
using Storeasy.Infrastructure.Stores;
using System.Text;

namespace Storeasy.Infrastructure.Eas;

/// <summary>
/// <see cref="IAppleProvisioningGateway"/> over App Store Connect: <c>GET /v1/bundleIds</c>,
/// <c>/v1/bundleIds/{id}/bundleIdCapabilities</c>, <c>/v1/bundleIds/{id}/profiles</c> and <c>/v1/profiles/{id}</c>. The API
/// key needs a role that may see certificates, identifiers and profiles.
/// </summary>
/// <param name="api"></param>
public sealed class AppleProvisioningGateway(StoreApiClient api) : IAppleProvisioningGateway
{
    private readonly StoreApiClient _api = api;

    /// <inheritdoc/>
    public async Task<AppleAppId> ReadAppIdAsync(string secretJson, string bundleId, CancellationToken cancellationToken)
    {
        var token = _api.AppleToken(secretJson);

        // The filter also matches longer bundle ids that start the same.
        var (matches, _) = await _api.AppleListAsync($"{StoreGateway.AppleBaseUrl}/v1/bundleIds?filter[identifier]={Uri.EscapeDataString(bundleId)}&fields[bundleIds]=identifier&limit=200", token, cancellationToken);
        var id = matches.Where(m => string.Equals(StoreApiClient.Text(StoreApiClient.Child(m, "attributes"), "identifier"), bundleId, StringComparison.OrdinalIgnoreCase)).Select(m => StoreApiClient.Text(m, "id")).FirstOrDefault();

        if (id == null)
            return new AppleAppId(false, [], []);

        var (capabilities, _) = await _api.AppleListAsync($"{StoreGateway.AppleBaseUrl}/v1/bundleIds/{Uri.EscapeDataString(id)}/bundleIdCapabilities?fields[bundleIdCapabilities]=capabilityType&limit=200", token, cancellationToken);
        var (profiles, _) = await _api.AppleListAsync($"{StoreGateway.AppleBaseUrl}/v1/bundleIds/{Uri.EscapeDataString(id)}/profiles?fields[profiles]=uuid,profileState,expirationDate&limit=200", token, cancellationToken);

        return new AppleAppId(true,
                              [.. capabilities.Select(c => StoreApiClient.Text(StoreApiClient.Child(c, "attributes"), "capabilityType")).Where(c => c != null)],
                              [.. profiles.Select(p => (Id: StoreApiClient.Text(p, "id"), Attributes: StoreApiClient.Child(p, "attributes")))
                                          .Select(p => new AppleProvisioningProfile(p.Id, StoreApiClient.Text(p.Attributes, "uuid"), StoreApiClient.Text(p.Attributes, "profileState"), StoreApiClient.Date(p.Attributes, "expirationDate")))]);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlySet<string>> ReadProfileEntitlementsAsync(string secretJson, string profileId, CancellationToken cancellationToken)
    {
        var root = await _api.JsonOrNotFoundAsync(HttpMethod.Get, $"{StoreGateway.AppleBaseUrl}/v1/profiles/{Uri.EscapeDataString(profileId)}?fields[profiles]=profileContent", _api.AppleToken(secretJson), null, cancellationToken);

        return root == null ? null : EntitlementsOf(StoreApiClient.Text(StoreApiClient.Child(StoreApiClient.Child(root.Value, "data"), "attributes"), "profileContent"));
    }

    /// <summary>
    /// The entitlement keys of a base64 provisioning profile (a signed envelope around a property list), or null.
    /// </summary>
    public static IReadOnlySet<string> EntitlementsOf(string profileContent)
    {
        try
        {
            var text = Encoding.UTF8.GetString(Convert.FromBase64String(profileContent ?? string.Empty));
            var start = text.IndexOf("<?xml", StringComparison.Ordinal);
            var end = text.IndexOf("</plist>", StringComparison.Ordinal);

            if (start < 0 || end < start)
                return null;

            var profile = PropertyListReader.ParseDictionary(Encoding.UTF8.GetBytes(text[start..(end + "</plist>".Length)]));

            return profile.TryGetValue("Entitlements", out var entitlements) && entitlements is Dictionary<string, object> granted ? granted.Keys.ToHashSet(StringComparer.Ordinal) : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
