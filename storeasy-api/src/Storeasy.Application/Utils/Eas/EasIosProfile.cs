using System.Text.Json;

namespace Storeasy.Application.Utils.Eas;

/// <summary>
/// The signing choices of an eas.json build profile for iOS.
/// </summary>
/// <param name="Simulator">A simulator build: it is not signed.</param>
/// <param name="Internal">Internal distribution (ad hoc or enterprise); else the App Store.</param>
/// <param name="Enterprise">Which internal kind, when the profile names it.</param>
/// <param name="LocalCredentials">The signing files come from the repository, not from EAS.</param>
public sealed record EasIosProfile(bool Simulator, bool Internal, bool? Enterprise, bool LocalCredentials)
{
    // Guards against profiles that extend each other in a circle.
    private const int _maxExtends = 5;

    private static readonly JsonDocumentOptions _json = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>
    /// Reads <paramref name="profile"/> with the profiles it extends; null when eas.json does not have it.
    /// </summary>
    public static EasIosProfile Read(string easJson, string profile)
    {
        try
        {
            using var document = JsonDocument.Parse(easJson ?? string.Empty, _json);
            var layers = Layers(Child(document.RootElement, "build"), profile);

            if (layers.Count == 0)
                return null;

            var provisioning = Value(layers, "enterpriseProvisioning");

            return new EasIosProfile(Value(layers, "simulator") == "true",
                                     Value(layers, "distribution") == "internal",
                                     provisioning == null ? null : provisioning == "universal",
                                     Value(layers, "credentialsSource") == "local");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Expo's <c>IosDistributionType</c> names a build of this profile can be signed with.
    /// </summary>
    public IReadOnlyList<string> Distributions => (Internal, Enterprise) switch
    {
        (false, _) => ["APP_STORE"],
        (true, true) => ["ENTERPRISE"],
        (true, false) => ["AD_HOC"],
        _ => ["AD_HOC", "ENTERPRISE"],
    };

    private static List<JsonElement> Layers(JsonElement build, string profile)
    {
        var layers = new List<JsonElement>();

        for (var name = profile; name != null && layers.Count <= _maxExtends; name = Text(layers[^1], "extends"))
        {
            if (Child(build, name) is not { ValueKind: JsonValueKind.Object } layer)
                break;

            layers.Add(layer);
        }

        return layers;
    }

    // The ios block wins over the common fields, the profile over what it extends.
    private static string Value(List<JsonElement> layers, string name)
        => layers.Select(l => Text(Child(l, "ios"), name)).Concat(layers.Select(l => Text(l, name))).FirstOrDefault(v => v != null);

    private static JsonElement Child(JsonElement element, string name) => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : default;

    private static string Text(JsonElement element, string name) => Child(element, name) switch
    {
        { ValueKind: JsonValueKind.String } value => value.GetString(),
        { ValueKind: JsonValueKind.True } => "true",
        { ValueKind: JsonValueKind.False } => "false",
        _ => null,
    };
}
