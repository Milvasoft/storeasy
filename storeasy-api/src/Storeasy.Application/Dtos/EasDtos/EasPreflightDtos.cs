namespace Storeasy.Application.Dtos.EasDtos;

/// <summary>
/// The check of an iOS build before it starts: what the app asks of Apple against its App ID and the signing files EAS holds.
/// </summary>
public class EasPreflightDto
{
    /// <summary>Whether signing was checked; false for a simulator build, which needs none.</summary>
    public bool Checked { get; set; }

    /// <summary>Whether a finding is a certain problem, so the start is refused unless it is overridden.</summary>
    public bool Blocking { get; set; }

    /// <summary>Build profile checked.</summary>
    public string Profile { get; set; }

    /// <summary>store or internal; null when eas.json could not be read (then store is assumed).</summary>
    public string Distribution { get; set; }

    /// <summary>File the entitlements were read from; null when they could not be determined.</summary>
    public string EntitlementsSource { get; set; }

    /// <summary>The app and its extensions named in the app config.</summary>
    public List<EasPreflightTargetDto> Targets { get; set; } = [];

    /// <summary>Problems, certain ones first.</summary>
    public List<EasPreflightFindingDto> Findings { get; set; } = [];

    /// <summary>When it was checked.</summary>
    public DateTime CheckedDate { get; set; }
}

/// <summary>
/// One signed target of an iOS build.
/// </summary>
public class EasPreflightTargetDto
{
    /// <summary>Bundle id.</summary>
    public string BundleId { get; set; }

    /// <summary>Capabilities switched on for the App ID (App Store Connect names); null when they could not be read.</summary>
    public List<string> AppIdCapabilities { get; set; }

    /// <summary>Entitlements the target needs, as far as they can be determined.</summary>
    public List<EasPreflightEntitlementDto> Entitlements { get; set; } = [];

    /// <summary>State of the provisioning profile EAS holds (Apple's word when it could be asked); null without one.</summary>
    public string ProfileState { get; set; }

    /// <summary>When that profile expires.</summary>
    public DateTime? ProfileExpirationDate { get; set; }

    /// <summary>When the distribution certificate EAS holds expires.</summary>
    public DateTime? CertificateExpirationDate { get; set; }
}

/// <summary>
/// An entitlement a target needs.
/// </summary>
public class EasPreflightEntitlementDto
{
    /// <summary>Entitlement key.</summary>
    public string Key { get; set; }

    /// <summary>Apple's name of its capability.</summary>
    public string Capability { get; set; }

    /// <summary>Where it comes from: the app config field or the config plugin.</summary>
    public string Source { get; set; }

    /// <summary>Whether the App ID has the capability; null when it cannot be told.</summary>
    public bool? OnAppId { get; set; }

    /// <summary>Whether the provisioning profile grants it; null when it cannot be told.</summary>
    public bool? InProfile { get; set; }
}

/// <summary>
/// A problem found before a build.
/// </summary>
public class EasPreflightFindingDto
{
    /// <summary>Stable code.</summary>
    public string Code { get; set; }

    /// <summary>Whether it is a certain problem (blocks the start); else a warning.</summary>
    public bool Blocking { get; set; }

    /// <summary>Bundle id it is about, when it is about one.</summary>
    public string BundleId { get; set; }

    /// <summary>What is wrong.</summary>
    public string Message { get; set; }

    /// <summary>What to do.</summary>
    public string Fix { get; set; }

    /// <summary>Where to do it.</summary>
    public string Url { get; set; }
}
