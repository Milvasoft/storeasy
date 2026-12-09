using FluentAssertions;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Content;
using Storeasy.Domain.Content;
using Storeasy.Domain.Enums;
using Storeasy.Infrastructure.Stores.Content;

namespace Storeasy.UnitTests.ContentTests;

/// <summary>
/// Creating a new App Store version: the plan checks and the App Store Connect request body.
/// </summary>
[Trait("Content Unit Tests", "New App Store version planner and request body.")]
public class VersionCreatePlannerTests
{
    [Theory]
    [InlineData("1", true)]
    [InlineData("1.3", true)]
    [InlineData("1.3.1", true)]
    [InlineData("10.20.300", true)]
    [InlineData("1.3.1.4", false)]
    [InlineData("1.3.", false)]
    [InlineData("v1.3", false)]
    [InlineData("1.3-beta", false)]
    [InlineData(" 1.3", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidVersionString_ShouldAcceptOneToThreeDottedNumbers(string version, bool expected)
        => VersionCreatePlanner.IsValidVersionString(version).Should().Be(expected);

    [Theory]
    [InlineData("1.3.1", "1.3.0", 1)]
    [InlineData("1.10", "1.9", 1)]
    [InlineData("1.3", "1.3.0", 0)]
    [InlineData("2", "10", -1)]
    public void CompareVersions_ShouldCompareNumberByNumber(string left, string right, int expected)
        => Math.Sign(VersionCreatePlanner.CompareVersions(left, right)).Should().Be(expected);

    [Fact]
    public void Check_WithOnlyALiveVersion_ShouldAllowAHigherVersion()
    {
        var snapshot = Snapshot(("1.3.0", "IOS", "READY_FOR_DISTRIBUTION"), ("1.2.0", "IOS", "REPLACED_WITH_NEW_VERSION"));

        VersionCreatePlanner.Check(snapshot, "IOS", "1.3.1").Should().BeNull();
    }

    [Theory]
    [InlineData("PREPARE_FOR_SUBMISSION")]
    [InlineData("DEVELOPER_REJECTED")]
    [InlineData("REJECTED")]
    [InlineData("METADATA_REJECTED")]
    [InlineData("WAITING_FOR_REVIEW")]
    [InlineData("INVALID_BINARY")]
    public void Check_WithAnOpenVersion_ShouldNameIt(string state)
    {
        var snapshot = Snapshot(("1.3.1", "IOS", state), ("1.3.0", "IOS", "READY_FOR_DISTRIBUTION"));

        var problem = VersionCreatePlanner.Check(snapshot, "IOS", "1.4.0");

        problem.Should().NotBeNull();
        problem.Value.ErrorKey.Should().Be(MessageKey.VersionStillOpen);
        problem.Value.Detail.Should().Be($"1.3.1 (IOS, {state})");
    }

    [Fact]
    public void Check_ShouldOnlyLookAtThePlatformAsked()
    {
        var snapshot = Snapshot(("2.0", "MAC_OS", "PREPARE_FOR_SUBMISSION"), ("1.3.0", "IOS", "READY_FOR_DISTRIBUTION"));

        VersionCreatePlanner.Check(snapshot, "IOS", "1.3.1").Should().BeNull("the open version is a macOS one");
        VersionCreatePlanner.Check(snapshot, "MAC_OS", "2.1")?.ErrorKey.Should().Be(MessageKey.VersionStillOpen);
    }

    [Theory]
    [InlineData("1.3.0")]
    [InlineData("1.3")]
    [InlineData("1.2.9")]
    public void Check_WithAVersionNotHigherThanTheLatest_ShouldFail(string version)
    {
        var snapshot = Snapshot(("1.3.0", "IOS", "READY_FOR_DISTRIBUTION"), ("1.10.0", "TV_OS", "READY_FOR_DISTRIBUTION"));

        var problem = VersionCreatePlanner.Check(snapshot, "IOS", version);

        problem.Should().NotBeNull();
        problem.Value.ErrorKey.Should().Be(MessageKey.VersionNotHigher);
        problem.Value.Detail.Should().Be("1.3.0 (IOS)");
    }

    [Fact]
    public void Check_WithAnInvalidVersionString_ShouldFail()
        => VersionCreatePlanner.Check(Snapshot(), "IOS", "1.3.x")?.ErrorKey.Should().Be(MessageKey.VersionStringInvalid);

    [Fact]
    public void Plan_ShouldDescribeTheNewVersionAndCarryTheChange()
    {
        var snapshot = Snapshot(("1.3.0", "IOS", "READY_FOR_DISTRIBUTION"));
        var change = new VersionCreateChange { Platform = "IOS", VersionString = "1.3.1", Copyright = "2026 Test", ReleaseType = "MANUAL", BuildId = "build-1" };

        var draft = VersionCreatePlanner.Plan(snapshot, change, "42");

        draft.Kind.Should().Be(ChangePlanKind.AppStoreVersionCreate);
        draft.Title.Should().Be("New version 1.3.1 (IOS)");
        draft.VersionString.Should().Be("1.3.1");
        draft.IsEmpty.Should().BeFalse();
        draft.Items[0].After.Should().Be("new version 1.3.1 (IOS)");
        draft.Items[0].Before.Should().Be("1.3.0");
        draft.Items[0].Action.Should().Be(ChangeAction.Create);
        draft.Items.Should().Contain(i => i.Field == "build" && i.After == "42");
        draft.Calls.Should().ContainSingle(c => c.Method == "POST" && c.Path == "/v1/appStoreVersions");
        draft.Changes.NewVersion.Should().BeSameAs(change);
        ContentSnapshots.PartsOf(ChangePlanKind.AppStoreVersionCreate).Should().Be(ContentParts.Release);
    }

    [Fact]
    public void VersionCreateBody_ShouldSendTheAttributesAndRelationships()
    {
        var body = AppleContentGateway.VersionCreateBody("app-1", new VersionCreateChange
        {
            Platform = "IOS",
            VersionString = "1.3.1",
            Copyright = "2026 Test",
            ReleaseType = "SCHEDULED",
            EarliestReleaseDate = new DateTime(2026, 12, 24, 9, 30, 0, DateTimeKind.Utc),
            BuildId = "build-1",
        });

        var data = body["data"]!;
        data["type"]!.GetValue<string>().Should().Be("appStoreVersions");
        data["attributes"]!["platform"]!.GetValue<string>().Should().Be("IOS");
        data["attributes"]!["versionString"]!.GetValue<string>().Should().Be("1.3.1");
        data["attributes"]!["copyright"]!.GetValue<string>().Should().Be("2026 Test");
        data["attributes"]!["releaseType"]!.GetValue<string>().Should().Be("SCHEDULED");
        data["attributes"]!["earliestReleaseDate"]!.GetValue<string>().Should().Be("2026-12-24T09:00:00+00:00");
        data["relationships"]!["app"]!["data"]!["type"]!.GetValue<string>().Should().Be("apps");
        data["relationships"]!["app"]!["data"]!["id"]!.GetValue<string>().Should().Be("app-1");
        data["relationships"]!["build"]!["data"]!["type"]!.GetValue<string>().Should().Be("builds");
        data["relationships"]!["build"]!["data"]!["id"]!.GetValue<string>().Should().Be("build-1");
    }

    [Fact]
    public void VersionCreateBody_WithoutOptionalValues_ShouldOnlySendPlatformVersionAndApp()
    {
        var body = AppleContentGateway.VersionCreateBody("app-1", new VersionCreateChange { Platform = "MAC_OS", VersionString = "2.0" });

        var data = body["data"]!.AsObject();
        data["attributes"]!.AsObject().Select(a => a.Key).Should().BeEquivalentTo(["platform", "versionString"]);
        data["relationships"]!.AsObject().Select(r => r.Key).Should().Equal("app");
        data.ContainsKey("id").Should().BeFalse("a create request has no id");
    }

    private static StoreContentSnapshot Snapshot(params (string Version, string Platform, string State)[] versions) => new()
    {
        Store = StoreKind.Apple,
        ExternalId = "app-1",
        Versions = [.. versions.Select((v, i) => new StoreVersionState { Id = $"v{i}", VersionString = v.Version, Platform = v.Platform, State = v.State })],
    };
}
