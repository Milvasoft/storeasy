using System.Globalization;

namespace Storeasy.Application.Utils.Eas;

/// <summary>
/// Judges an iOS build before it starts. A finding blocks only when the sources read leave no doubt: the build profile is
/// known, the entitlement is stated by a static app config, and Apple or Expo itself answered. Everything else is a warning.
/// </summary>
public static class EasPreflightRules
{
    /// <summary>
    /// Days before an expiry from which storeasy warns.
    /// </summary>
    public const int ExpiryWarningDays = 30;

    /// <summary>
    /// The entitlements of a target with what the App ID and the provisioning profile say about them. Entitlements that need
    /// no capability storeasy knows are left out.
    /// </summary>
    public static List<EasEntitlementState> Entitlements(EasIosTarget target, AppleAppId appId, IReadOnlySet<string> profileEntitlements)
        => [.. target.Entitlements.Select(e => (Entitlement: e, Capability: AppleCapabilities.Of(e.Key)))
                                  .Where(e => e.Capability != null)
                                  .Select(e => new EasEntitlementState(e.Entitlement,
                                                                       e.Capability,
                                                                       appId is not { Found: true } || e.Capability.Type == null ? null : appId.Capabilities.Contains(e.Capability.Type),
                                                                       profileEntitlements?.Contains(e.Entitlement.Key)))];

    /// <summary>
    /// The stored signing files of a target for the build profile; null when EAS has none. <paramref name="profile"/> null
    /// means eas.json could not be read: a store build is assumed.
    /// </summary>
    public static ExpoIosSigning SigningOf(ExpoIosCredentials credentials, EasIosProfile profile)
        => (profile?.Distributions ?? ["APP_STORE"]).Select(d => credentials?.Signing.FirstOrDefault(s => s.Distribution == d)).FirstOrDefault(s => s != null);

    /// <summary>
    /// Apple's record of the provisioning profile EAS holds, or null.
    /// </summary>
    public static AppleProvisioningProfile AppleProfileOf(AppleAppId appId, ExpoIosSigning signing)
        => signing == null ? null : appId?.Profiles.FirstOrDefault(p => (signing.ProfileId != null && p.Id == signing.ProfileId) || (signing.ProfileUuid != null && string.Equals(p.Uuid, signing.ProfileUuid, StringComparison.OrdinalIgnoreCase)));

    /// <summary>
    /// The findings of one target.
    /// </summary>
    public static List<EasFinding> Judge(EasTargetEvidence evidence, DateTime now)
    {
        // With files from the repository, what EAS holds plays no part in the build.
        if (evidence.Profile?.LocalCredentials == true)
            return [.. MissingCapabilities(evidence, renewed: false, certain: false)];

        var certain = evidence.Profile != null;
        var signing = Signing(evidence, now, certain).ToList();
        var replaced = signing.Any(f => f.Code is MessageKey.EasPreflightCredentialsMissing or MessageKey.EasPreflightProfileExpired or MessageKey.EasPreflightProfileInvalid);

        return [.. signing, .. MissingCapabilities(evidence, renewed: replaced && evidence.CanRenew, certain)];
    }

    private static IEnumerable<EasFinding> Signing(EasTargetEvidence evidence, DateTime now, bool certain)
    {
        if (!evidence.CredentialsRead)
            yield break;

        // With an App Store Connect API key on expo.dev, a non interactive EAS build renews broken signing files itself.
        var blocking = certain && !evidence.CanRenew;
        var signing = evidence.Signing;

        if (signing?.ProfileExpirationDate == null || signing.CertificateExpirationDate == null)
        {
            yield return new EasFinding(MessageKey.EasPreflightCredentialsMissing, MessageKey.EasPreflightCredentialsFix, blocking, evidence.BundleId, EasFixPlace.Expo, []);
            yield break;
        }

        if (Expiry(signing.CertificateExpirationDate.Value, now, MessageKey.EasPreflightCertificateExpired, MessageKey.EasPreflightCertificateExpiresSoon) is (string certificate, bool ended))
            yield return new EasFinding(certificate, MessageKey.EasPreflightCertificateFix, ended && blocking, evidence.BundleId, EasFixPlace.Expo, [Day(signing.CertificateExpirationDate.Value)]);

        var expiration = evidence.AppleProfile?.ExpirationDate ?? signing.ProfileExpirationDate.Value;
        var expiry = Expiry(expiration, now, MessageKey.EasPreflightProfileExpired, MessageKey.EasPreflightProfileExpiresSoon);

        if (expiry is (string code, bool expired))
            yield return new EasFinding(code, MessageKey.EasPreflightProfileFix, expired && blocking, evidence.BundleId, EasFixPlace.Expo, [Day(expiration)]);

        if (expiry is (_, true))
            yield break;

        // Apple's answer is current; Expo's is from when the profile was stored, so alone it is only a hint.
        if (evidence.AppleProfile != null ? evidence.AppleProfile.State == "INVALID" : string.Equals(signing.ProfileStatus, "invalid", StringComparison.OrdinalIgnoreCase))
            yield return new EasFinding(MessageKey.EasPreflightProfileInvalid, MessageKey.EasPreflightProfileFix, blocking && evidence.AppleProfile != null, evidence.BundleId, EasFixPlace.Expo, []);
        else if (evidence.AppleProfile == null && evidence.AppId is { Found: true })
            yield return new EasFinding(MessageKey.EasPreflightProfileNotAtApple, MessageKey.EasPreflightProfileFix, false, evidence.BundleId, EasFixPlace.Expo, []);
    }

    private static IEnumerable<EasFinding> MissingCapabilities(EasTargetEvidence evidence, bool renewed, bool certain)
    {
        if (evidence.AppId is { Found: false })
            yield return new EasFinding(MessageKey.EasPreflightAppIdNotFound, MessageKey.EasPreflightAppIdFix, false, evidence.BundleId, EasFixPlace.Apple, []);

        var offAppId = evidence.Entitlements.Where(e => e.OnAppId == false).ToList();
        var offProfile = evidence.Entitlements.Where(e => e.OnAppId != false && e.InProfile == false).ToList();

        // A profile that still grants the entitlement signs the build even though the App ID lost the capability.
        foreach (var group in offAppId.GroupBy(e => certain && !renewed && e.Needed.Certain && e.InProfile != true))
            yield return new EasFinding(MessageKey.EasPreflightCapabilityMissing, MessageKey.EasPreflightCapabilityFix, group.Key, evidence.BundleId, EasFixPlace.Apple, [Names(group)]);

        foreach (var group in offProfile.GroupBy(e => certain && !renewed && e.Needed.Certain))
            yield return new EasFinding(MessageKey.EasPreflightEntitlementNotInProfile, MessageKey.EasPreflightProfileFix, group.Key, evidence.BundleId, EasFixPlace.Expo, [Names(group)]);
    }

    private static (string Code, bool Expired)? Expiry(DateTime date, DateTime now, string expired, string soon)
        => date <= now ? (expired, true) : date <= now.AddDays(ExpiryWarningDays) ? (soon, false) : null;

    private static string Names(IEnumerable<EasEntitlementState> entitlements) => string.Join(", ", entitlements.Select(e => $"{e.Capability.Name} ({e.Needed.Key}, {e.Needed.Source})"));

    private static string Day(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

/// <summary>
/// An entitlement a target needs and who grants it.
/// </summary>
/// <param name="Needed">Entitlement.</param>
/// <param name="Capability">Its capability.</param>
/// <param name="OnAppId">Whether the App ID has the capability; null when it cannot be told.</param>
/// <param name="InProfile">Whether the provisioning profile grants it; null when it cannot be told.</param>
public sealed record EasEntitlementState(EasNeededEntitlement Needed, AppleCapability Capability, bool? OnAppId, bool? InProfile);

/// <summary>
/// Everything read about one target.
/// </summary>
/// <param name="BundleId">Bundle id.</param>
/// <param name="Profile">Build profile, or null when eas.json could not be read.</param>
/// <param name="CredentialsRead">Whether Expo answered with the stored credentials.</param>
/// <param name="CanRenew">Whether expo.dev has an App Store Connect API key for the target, so EAS can renew its files.</param>
/// <param name="Signing">Stored signing files, or null.</param>
/// <param name="AppId">App ID, or null when Apple could not be asked.</param>
/// <param name="AppleProfile">Apple's record of the stored profile, or null.</param>
/// <param name="Entitlements">Needed entitlements.</param>
public sealed record EasTargetEvidence(string BundleId,
                                       EasIosProfile Profile,
                                       bool CredentialsRead,
                                       bool CanRenew,
                                       ExpoIosSigning Signing,
                                       AppleAppId AppId,
                                       AppleProvisioningProfile AppleProfile,
                                       List<EasEntitlementState> Entitlements);

/// <summary>
/// A finding before it is put into words.
/// </summary>
/// <param name="Code">Message key, also the stable code.</param>
/// <param name="FixKey">Message key of what to do.</param>
/// <param name="Blocking">Whether it is a certain problem.</param>
/// <param name="BundleId">Bundle id, or null.</param>
/// <param name="Place">Where it is fixed.</param>
/// <param name="Args">Arguments of the message.</param>
public sealed record EasFinding(string Code, string FixKey, bool Blocking, string BundleId, EasFixPlace Place, List<string> Args);
