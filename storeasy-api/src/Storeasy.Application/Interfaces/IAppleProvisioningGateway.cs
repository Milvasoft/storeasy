namespace Storeasy.Application.Interfaces;

/// <summary>
/// An App ID as App Store Connect reports it.
/// </summary>
/// <param name="Found">Whether the account has an App ID with exactly this bundle id.</param>
/// <param name="Capabilities">Capability types switched on (<c>HEALTHKIT</c>, <c>PUSH_NOTIFICATIONS</c>...).</param>
/// <param name="Profiles">Its provisioning profiles, without their content.</param>
public sealed record AppleAppId(bool Found, List<string> Capabilities, List<AppleProvisioningProfile> Profiles);

/// <summary>
/// A provisioning profile, without its content.
/// </summary>
/// <param name="Id">Apple's id.</param>
/// <param name="Uuid">UUID inside the profile.</param>
/// <param name="State">ACTIVE or INVALID.</param>
/// <param name="ExpirationDate">Expires.</param>
public sealed record AppleProvisioningProfile(string Id, string Uuid, string State, DateTime? ExpirationDate);

/// <summary>
/// Reads App IDs and provisioning profiles from App Store Connect. Read only. Failures throw <c>StoreCallException</c>.
/// </summary>
public interface IAppleProvisioningGateway
{
    /// <summary>The App ID with exactly <paramref name="bundleId"/>, its capabilities and its profiles.</summary>
    Task<AppleAppId> ReadAppIdAsync(string secretJson, string bundleId, CancellationToken cancellationToken);

    /// <summary>
    /// The entitlement keys a provisioning profile grants, or null when they cannot be read. The profile is parsed in memory;
    /// its content is not returned, stored or logged.
    /// </summary>
    Task<IReadOnlySet<string>> ReadProfileEntitlementsAsync(string secretJson, string profileId, CancellationToken cancellationToken);
}
