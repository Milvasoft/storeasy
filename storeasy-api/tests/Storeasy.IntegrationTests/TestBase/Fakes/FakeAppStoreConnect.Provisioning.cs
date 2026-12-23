using System.Collections.Concurrent;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Storeasy.IntegrationTests.TestBase.Fakes;

/// <summary>
/// The App ID resources of App Store Connect that the check before an iOS build reads: <c>bundleIds</c>, their capabilities
/// and provisioning profiles. Read only: any other method on them is not routed.
/// </summary>
public sealed partial class FakeAppStoreConnect
{
    /// <summary>
    /// App IDs by bundle id: capability types switched on, and the entitlements its one profile (id <c>profile-{bundle id}</c>)
    /// grants.
    /// </summary>
    public ConcurrentDictionary<string, (string[] Capabilities, string[] Entitlements)> AppIds { get; } = new(StringComparer.Ordinal);

    private HttpResponseMessage RouteProvisioning(string method, string path, System.Collections.Specialized.NameValueCollection query)
    {
        Match m;

        if (method != "GET")
            return null;

        if (path == "/v1/bundleIds")
            return Data(AppIds.Keys.Where(k => k.StartsWith(query["filter[identifier]"] ?? string.Empty, StringComparison.Ordinal)).Select(k => Resource("bundleIds", k, new JsonObject { ["identifier"] = k })));

        if ((m = Path("^/v1/bundleIds/([^/]+)/bundleIdCapabilities$", path)).Success)
            return Data(AppIds[m.Groups[1].Value].Capabilities.Select(c => Resource("bundleIdCapabilities", c, new JsonObject { ["capabilityType"] = c })));

        if ((m = Path("^/v1/bundleIds/([^/]+)/profiles$", path)).Success)
            return Data([Resource("profiles", $"profile-{m.Groups[1].Value}", new JsonObject { ["uuid"] = $"uuid-{m.Groups[1].Value}", ["profileState"] = "ACTIVE", ["expirationDate"] = DateTime.UtcNow.AddDays(200).ToString("O") })]);

        return (m = Path("^/v1/profiles/profile-([^/]+)$", path)).Success
            ? Ok(new JsonObject { ["data"] = Resource("profiles", $"profile-{m.Groups[1].Value}", new JsonObject { ["profileContent"] = ProfileContent(AppIds[m.Groups[1].Value].Entitlements) }) })
            : null;
    }

    private static HttpResponseMessage Data(IEnumerable<JsonObject> items) => Ok(new JsonObject { ["data"] = new JsonArray([.. items.Select(i => (JsonNode)i)]) });

    private static string ProfileContent(string[] entitlements)
        => Convert.ToBase64String(Encoding.UTF8.GetBytes($"signed<?xml version=\"1.0\" encoding=\"UTF-8\"?><plist version=\"1.0\"><dict><key>Entitlements</key><dict>{string.Concat(entitlements.Select(e => $"<key>{e}</key><true/>"))}</dict></dict></plist>signature"));
}
