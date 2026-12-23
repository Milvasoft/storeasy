namespace Storeasy.Application.Utils.Eas;

/// <summary>
/// Which App ID capability an entitlement needs. The entitlements and names follow eas-cli's list
/// (packages/eas-cli/src/credentials/ios/appstore/capabilityList.ts), the types App Store Connect's <c>CapabilityType</c>.
/// </summary>
public static class AppleCapabilities
{
    private static readonly Dictionary<string, AppleCapability> _byEntitlement = new(StringComparer.Ordinal)
    {
        ["aps-environment"] = new("Push Notifications", "PUSH_NOTIFICATIONS"),
        ["com.apple.developer.applesignin"] = new("Sign In with Apple", "APPLE_ID_AUTH"),
        ["com.apple.developer.associated-domains"] = new("Associated Domains", "ASSOCIATED_DOMAINS"),
        ["com.apple.developer.healthkit"] = new("HealthKit", "HEALTHKIT"),
        ["com.apple.developer.homekit"] = new("HomeKit", "HOMEKIT"),
        ["com.apple.security.application-groups"] = new("App Groups", "APP_GROUPS"),
        ["com.apple.developer.in-app-payments"] = new("Apple Pay Payment Processing", "APPLE_PAY"),
        ["com.apple.developer.icloud-container-identifiers"] = new("iCloud", "ICLOUD"),
        ["com.apple.developer.pass-type-identifiers"] = new("Wallet", "WALLET"),
        ["com.apple.developer.siri"] = new("SiriKit", "SIRIKIT"),
        ["com.apple.developer.nfc.readersession.formats"] = new("NFC Tag Reading", "NFC_TAG_READING"),
        ["com.apple.developer.networking.networkextension"] = new("Network Extensions", "NETWORK_EXTENSIONS"),
        ["com.apple.developer.networking.vpn.api"] = new("Personal VPN", "PERSONAL_VPN"),
        ["com.apple.developer.networking.multipath"] = new("Multipath", "MULTIPATH"),
        ["com.apple.developer.networking.wifi-info"] = new("Access WiFi Information", "ACCESS_WIFI_INFORMATION"),
        ["com.apple.developer.networking.HotspotConfiguration"] = new("Hotspot", "HOT_SPOT"),
        ["com.apple.developer.networking.custom-protocol"] = new("Custom Network Protocol", "NETWORK_CUSTOM_PROTOCOL"),
        ["com.apple.external-accessory.wireless-configuration"] = new("Wireless Accessory Configuration", "WIRELESS_ACCESSORY_CONFIGURATION"),
        ["com.apple.developer.ClassKit-environment"] = new("ClassKit", "CLASSKIT"),
        ["com.apple.developer.authentication-services.autofill-credential-provider"] = new("AutoFill Credential Provider", "AUTOFILL_CREDENTIAL_PROVIDER"),
        ["com.apple.developer.default-data-protection"] = new("Data Protection", "DATA_PROTECTION"),
        ["com.apple.developer.coremedia.hls.low-latency"] = new("Low Latency HLS", "COREMEDIA_HLS_LOW_LATENCY"),
        ["com.apple.developer.maps"] = new("Maps", "MAPS"),
        ["inter-app-audio"] = new("Inter-App Audio", "INTER_APP_AUDIO"),

        // App Store Connect's API does not list these capabilities; only the provisioning profile tells whether they are on.
        ["com.apple.developer.usernotifications.time-sensitive"] = new("Time Sensitive Notifications", null),
        ["com.apple.developer.usernotifications.communication"] = new("Communication Notifications", null),
        ["com.apple.developer.family-controls"] = new("Family Controls", null),
        ["com.apple.developer.group-session"] = new("Group Activities", null),
        ["com.apple.developer.weatherkit"] = new("WeatherKit", null),
        ["com.apple.developer.kernel.extended-virtual-addressing"] = new("Extended Virtual Address Space", null),
        ["com.apple.developer.kernel.increased-memory-limit"] = new("Increased Memory Limit", null),
        ["com.apple.developer.devicecheck.appattest-environment"] = new("App Attest", null),
        ["com.apple.developer.user-fonts"] = new("Fonts", null),
        ["com.apple.developer.push-to-talk"] = new("Push to Talk", null),
        ["com.apple.developer.shared-with-you"] = new("Shared with You", null),
        ["com.apple.developer.proximity-reader.payment.acceptance"] = new("Tap to Pay on iPhone", null),
        ["com.apple.developer.matter.allow-setup-payload"] = new("Matter Allow Setup Payload", null),
        ["com.apple.developer.sensitivecontentanalysis.client"] = new("Sensitive Content Analysis", null),
        ["com.apple.developer.journal.allow"] = new("Journaling Suggestions", null),
    };

    /// <summary>
    /// The capability of an entitlement, or null when the entitlement needs none that storeasy knows.
    /// </summary>
    public static AppleCapability Of(string entitlement) => _byEntitlement.GetValueOrDefault(entitlement);
}

/// <summary>
/// A capability of an App ID.
/// </summary>
/// <param name="Name">Name on developer.apple.com.</param>
/// <param name="Type">App Store Connect's <c>CapabilityType</c>; null when its API does not list the capability.</param>
public sealed record AppleCapability(string Name, string Type);
