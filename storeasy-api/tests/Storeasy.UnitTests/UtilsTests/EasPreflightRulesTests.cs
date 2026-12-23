using FluentAssertions;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Eas;
using Storeasy.Infrastructure.Eas;
using System.Text;

namespace Storeasy.UnitTests.UtilsTests;

[Trait("Utils Unit Tests", "The check before an iOS EAS build: entitlements of a static app config and known plugins, signing choices of eas.json, missing capabilities, expired and invalid profiles, and what blocks or only warns.")]
public class EasPreflightRulesTests
{
    private const string _bundleId = "com.example.pusula";
    private const string _healthKit = "com.apple.developer.healthkit";

    private static readonly DateTime _now = new(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);
    private static readonly EasIosProfile _store = new(false, false, null, false);
    private static readonly AppleProvisioningProfile _active = new("P1", "uuid-1", "ACTIVE", _now.AddDays(200));

    private static ExpoIosSigning Files(int profileDays = 200, int certificateDays = 200, string status = "active") => new("APP_STORE", _now.AddDays(certificateDays), "P1", "UUID-1", status, _now.AddDays(profileDays));

    private static EasTargetEvidence Evidence(EasIosProfile profile, ExpoIosSigning signing, AppleProvisioningProfile apple, string[] capabilities, string[] granted, bool canRenew = false, bool certain = true)
    {
        var appId = capabilities == null ? null : new AppleAppId(true, [.. capabilities], apple == null ? [] : [apple]);
        var target = new EasIosTarget(_bundleId, [new EasNeededEntitlement(_healthKit, "ios.entitlements", certain)]);

        return new EasTargetEvidence(_bundleId, profile, true, canRenew, signing, appId, apple, EasPreflightRules.Entitlements(target, appId, granted?.ToHashSet()));
    }

    [Fact]
    public void Config_ShouldReadEntitlementsPluginsAndExtensions()
    {
        var config = EasIosConfig.Read("""
            { "expo": { // the app
                "ios": {
                  "bundleIdentifier": "com.example.pusula",
                  "associatedDomains": ["applinks:example.com"],
                  "usesAppleSignIn": true,
                  "entitlements": { "com.apple.developer.healthkit": true, "com.apple.developer.homekit": false }
                },
                "plugins": ["expo-router", ["expo-notifications", { "enableRemoteNotifications": false }], ["@stripe/stripe-react-native", { "merchantIdentifier": "merchant.example" }]],
                "extra": { "eas": { "build": { "experimental": { "ios": { "appExtensions": [{ "targetName": "Share", "bundleIdentifier": "com.example.pusula.share", "entitlements": { "com.apple.security.application-groups": ["group.example"] } }] } } } } }
            } }
            """);

        config.Targets.Should().HaveCount(2);
        config.Targets[0].Entitlements.Select(e => (e.Key, e.Certain)).Should().BeEquivalentTo([(_healthKit, true), ("com.apple.developer.associated-domains", true), ("com.apple.developer.in-app-payments", true), ("com.apple.developer.applesignin", false)]);
        config.Targets[1].BundleId.Should().Be("com.example.pusula.share");
        config.Targets[1].Entitlements.Should().ContainSingle(e => e.Key == "com.apple.security.application-groups");
        EasIosConfig.Read("export default {}").Should().BeNull();
    }

    [Fact]
    public void Profile_ShouldFollowExtends_AndPreferTheIosBlock()
    {
        const string easJson = """{ "build": { "base": { "distribution": "internal", "ios": { "enterpriseProvisioning": "adhoc" } }, "preview": { "extends": "base" }, "production": { "extends": "base", "distribution": "store" }, "sim": { "ios": { "simulator": true } }, "local": { "credentialsSource": "local" }, "loop": { "extends": "loop" } } }""";

        EasIosProfile.Read(easJson, "preview").Distributions.Should().Equal("AD_HOC");
        EasIosProfile.Read(easJson, "production").Distributions.Should().Equal("APP_STORE");
        EasIosProfile.Read(easJson, "sim").Simulator.Should().BeTrue();
        EasIosProfile.Read(easJson, "local").LocalCredentials.Should().BeTrue();
        EasIosProfile.Read(easJson, "loop").Should().NotBeNull();
        EasIosProfile.Read(easJson, "missing").Should().BeNull();
        EasIosProfile.Read("not json", "production").Should().BeNull();
    }

    [Fact]
    public void Judge_ShouldFindNothing_WhenEverythingFits()
        => EasPreflightRules.Judge(Evidence(_store, Files(), _active, ["HEALTHKIT"], [_healthKit]), _now).Should().BeEmpty();

    [Fact]
    public void Judge_ShouldBlockAMissingCapability_AndAProfileWithoutTheEntitlement()
    {
        EasPreflightRules.Judge(Evidence(_store, Files(), _active, [], []), _now).Should().ContainSingle().Which.Should().BeEquivalentTo(new { Code = MessageKey.EasPreflightCapabilityMissing, Blocking = true, BundleId = _bundleId }, o => o.ExcludingMissingMembers());
        EasPreflightRules.Judge(Evidence(_store, Files(), _active, ["HEALTHKIT"], []), _now).Should().ContainSingle().Which.Should().BeEquivalentTo(new { Code = MessageKey.EasPreflightEntitlementNotInProfile, Blocking = true }, o => o.ExcludingMissingMembers());
    }

    [Fact]
    public void Judge_ShouldOnlyWarn_WhenASourceIsUncertain()
    {
        EasPreflightRules.Judge(Evidence(_store, Files(), _active, [], [], certain: false), _now).Should().OnlyContain(f => !f.Blocking);
        EasPreflightRules.Judge(Evidence(null, Files(-1), _active with { ExpirationDate = _now.AddDays(-1) }, [], []), _now).Should().HaveCount(2).And.OnlyContain(f => !f.Blocking, "eas.json could not be read");
        EasPreflightRules.Judge(Evidence(new EasIosProfile(false, false, null, true), Files(-1), null, [], null), _now).Should().ContainSingle().Which.Blocking.Should().BeFalse("the files come from the repository");
        EasPreflightRules.Judge(Evidence(_store, Files(status: "invalid"), null, null, null), _now).Should().ContainSingle().Which.Should().BeEquivalentTo(new { Code = MessageKey.EasPreflightProfileInvalid, Blocking = false }, o => o.ExcludingMissingMembers());
    }

    [Fact]
    public void Judge_ShouldReportExpiredInvalidAndMissingSigningFiles()
    {
        EasPreflightRules.Judge(Evidence(_store, null, null, ["HEALTHKIT"], null), _now).Should().ContainSingle(f => f.Code == MessageKey.EasPreflightCredentialsMissing && f.Blocking);
        EasPreflightRules.Judge(Evidence(_store, Files(), _active with { State = "INVALID" }, ["HEALTHKIT"], [_healthKit]), _now).Should().ContainSingle(f => f.Code == MessageKey.EasPreflightProfileInvalid && f.Blocking);
        EasPreflightRules.Judge(Evidence(_store, Files(certificateDays: -1), _active, ["HEALTHKIT"], [_healthKit]), _now).Should().ContainSingle(f => f.Code == MessageKey.EasPreflightCertificateExpired && f.Blocking);
        EasPreflightRules.Judge(Evidence(_store, Files(), _active with { ExpirationDate = _now.AddDays(12) }, ["HEALTHKIT"], [_healthKit]), _now).Should().ContainSingle(f => f.Code == MessageKey.EasPreflightProfileExpiresSoon && !f.Blocking);
        EasPreflightRules.Judge(Evidence(_store, Files(), _active with { State = "INVALID" }, [], [], canRenew: true), _now).Should().HaveCount(2).And.OnlyContain(f => !f.Blocking, "EAS renews the profile with the stored API key");
    }

    [Fact]
    public void ProfileContent_ShouldGiveTheEntitlementKeysOnly()
    {
        var content = Convert.ToBase64String(Encoding.UTF8.GetBytes("""signed<?xml version="1.0" encoding="UTF-8"?><plist version="1.0"><dict><key>Name</key><string>x</string><key>Entitlements</key><dict><key>com.apple.developer.healthkit</key><true/></dict></dict></plist>tail"""));

        AppleProvisioningGateway.EntitlementsOf(content).Should().BeEquivalentTo([_healthKit]);
        AppleProvisioningGateway.EntitlementsOf("not base64!").Should().BeNull();
        AppleProvisioningGateway.EntitlementsOf(null).Should().BeNull();
    }
}
