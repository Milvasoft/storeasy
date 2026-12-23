using System.Text.Json;

namespace Storeasy.Application.Utils.Eas;

/// <summary>
/// What a static app config (<c>app.json</c>) says about the signed targets of an iOS build.
/// </summary>
/// <param name="Targets">The app first, then the extensions the config names.</param>
public sealed record EasIosConfig(List<EasIosTarget> Targets)
{
    private const string _appleSignIn = "com.apple.developer.applesignin";
    private const string _push = "aps-environment";
    private const string _appGroups = "com.apple.security.application-groups";
    private const string _healthKit = "com.apple.developer.healthkit";
    private const string _iCloud = "com.apple.developer.icloud-container-identifiers";

    private static readonly JsonDocumentOptions _json = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>
    /// Config plugins known to add an entitlement to the app, with a check of their options where the entitlement depends on
    /// them (docs/eas-builds.md lists them).
    /// </summary>
    private static readonly Dictionary<string, (string Entitlement, Func<JsonElement, bool> Applies)> _plugins = new(StringComparer.Ordinal)
    {
        ["expo-notifications"] = (_push, options => !IsFalse(options, "enableRemoteNotifications")),
        ["expo-apple-authentication"] = (_appleSignIn, _ => true),
        ["react-native-health"] = (_healthKit, _ => true),
        ["@kingstinct/react-native-healthkit"] = (_healthKit, _ => true),
        ["react-native-nfc-manager"] = ("com.apple.developer.nfc.readersession.formats", _ => true),
        ["@stripe/stripe-react-native"] = ("com.apple.developer.in-app-payments", options => HasValue(options, "merchantIdentifier")),
        ["expo-share-intent"] = (_appGroups, options => !IsTrue(options, "disableIOS")),
    };

    /// <summary>
    /// Reads an <c>app.json</c> (with or without its <c>expo</c> root); null when the text is not one.
    /// </summary>
    public static EasIosConfig Read(string appJson)
    {
        try
        {
            using var document = JsonDocument.Parse(appJson ?? string.Empty, _json);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return null;

            var root = Child(document.RootElement, "expo") is { ValueKind: JsonValueKind.Object } expo ? expo : document.RootElement;
            var ios = Child(root, "ios");
            var targets = new List<EasIosTarget> { new(Text(ios, "bundleIdentifier"), [.. Entitlements(root, ios).DistinctBy(e => e.Key)]) };
            var extensions = Child(Child(Child(Child(Child(Child(root, "extra"), "eas"), "build"), "experimental"), "ios"), "appExtensions");

            if (extensions.ValueKind == JsonValueKind.Array)
                targets.AddRange(extensions.EnumerateArray().Where(e => Text(e, "bundleIdentifier") != null).Select(e => new EasIosTarget(Text(e, "bundleIdentifier"), [.. Declared(Child(e, "entitlements"), "appExtensions")])));

            return new EasIosConfig(targets);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IEnumerable<EasNeededEntitlement> Entitlements(JsonElement root, JsonElement ios)
    {
        foreach (var entitlement in Declared(Child(ios, "entitlements"), "ios.entitlements"))
            yield return entitlement;

        if (Child(ios, "associatedDomains") is { ValueKind: JsonValueKind.Array } domains && domains.GetArrayLength() > 0)
            yield return new EasNeededEntitlement("com.apple.developer.associated-domains", "ios.associatedDomains", true);

        if (Child(root, "plugins") is { ValueKind: JsonValueKind.Array } plugins)
        {
            foreach (var plugin in plugins.EnumerateArray())
            {
                var (name, options) = Plugin(plugin);

                if (name != null && _plugins.TryGetValue(name, out var known) && known.Applies(options))
                    yield return new EasNeededEntitlement(known.Entitlement, name, true);
            }
        }

        // These two only take effect when the package is installed (expo-apple-authentication, expo-document-picker), which
        // the app config does not tell.
        if (IsTrue(ios, "usesAppleSignIn"))
            yield return new EasNeededEntitlement(_appleSignIn, "ios.usesAppleSignIn", false);

        if (IsTrue(ios, "usesIcloudStorage"))
            yield return new EasNeededEntitlement(_iCloud, "ios.usesIcloudStorage", false);
    }

    // An entitlement set to false (or an empty list) asks for nothing.
    private static IEnumerable<EasNeededEntitlement> Declared(JsonElement entitlements, string source)
        => entitlements.ValueKind != JsonValueKind.Object
            ? []
            : entitlements.EnumerateObject()
                          .Where(e => e.Value.ValueKind is not (JsonValueKind.False or JsonValueKind.Null) && !(e.Value.ValueKind == JsonValueKind.Array && e.Value.GetArrayLength() == 0))
                          .Select(e => new EasNeededEntitlement(e.Name, source, true));

    // "name" or ["name", { options }].
    private static (string Name, JsonElement Options) Plugin(JsonElement plugin)
    {
        if (plugin.ValueKind == JsonValueKind.String)
            return (plugin.GetString(), default);

        if (plugin.ValueKind != JsonValueKind.Array || plugin.GetArrayLength() == 0 || plugin[0].ValueKind != JsonValueKind.String)
            return (null, default);

        return (plugin[0].GetString(), plugin.GetArrayLength() > 1 ? plugin[1] : default);
    }

    private static bool HasValue(JsonElement options, string name) => Child(options, name) is { ValueKind: JsonValueKind.String or JsonValueKind.Array } value && value.ToString() is not ("" or "[]");

    private static bool IsTrue(JsonElement element, string name) => Child(element, name).ValueKind == JsonValueKind.True;

    private static bool IsFalse(JsonElement element, string name) => Child(element, name).ValueKind == JsonValueKind.False;

    private static JsonElement Child(JsonElement element, string name) => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : default;

    private static string Text(JsonElement element, string name) => Child(element, name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;
}

/// <summary>
/// A signed target of an iOS build.
/// </summary>
/// <param name="BundleId">Bundle id; null when the config does not name it.</param>
/// <param name="Entitlements">Entitlements it needs.</param>
public sealed record EasIosTarget(string BundleId, List<EasNeededEntitlement> Entitlements);

/// <summary>
/// An entitlement a target needs.
/// </summary>
/// <param name="Key">Entitlement key.</param>
/// <param name="Source">Config field or plugin it comes from.</param>
/// <param name="Certain">Whether the build surely asks for it.</param>
public sealed record EasNeededEntitlement(string Key, string Source, bool Certain);
