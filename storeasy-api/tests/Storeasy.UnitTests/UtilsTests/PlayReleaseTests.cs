using FluentAssertions;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Events;
using Storeasy.Infrastructure.Events;
using Storeasy.Infrastructure.Stores.Content;

namespace Storeasy.UnitTests.UtilsTests;

[Trait("Utils Unit Tests", "Google Play release states: keys, rejection rules per track, changes from the listed releases, the retried commit answer.")]
public class PlayReleaseTests
{
    private static AppVersionState Known(string id, string state) => new() { ExternalVersionId = id, VersionString = "1.0", BuildNumber = "1", State = state };

    [Theory]
    [InlineData("RELEASE_LIFECYCLE_STATE_NOT_APPROVED", "NOT_APPROVED")]
    [InlineData("IN_REVIEW", "IN_REVIEW")]
    [InlineData("RELEASE_LIFECYCLE_STATE_UNSPECIFIED", null)]
    [InlineData(null, null)]
    public void Normalize_ShouldDropThePrefix(string state, string expected) => PlayReleaseStates.Normalize(state).Should().Be(expected);

    [Fact]
    public void ExternalId_ShouldBeTheTrackWithTheHighestCode()
    {
        PlayReleaseStates.ExternalId("tv:production", ["9", "60", "12"], "2.4").Should().Be("tv:production/60");
        PlayReleaseStates.ExternalId("alpha", [], "a/b").Should().Be("alpha/name:a-b");
        PlayReleaseStates.ExternalId("alpha", null, null).Should().BeNull();
        PlayReleaseStates.ExternalId(new string('t', 200), ["1"], null).Should().HaveLength(100).And.EndWith("/1");
        PlayReleaseStates.TrackOf("tv:production/60").Should().Be("tv:production");
        PlayReleaseStates.TrackOf(null).Should().BeNull();
    }

    [Theory]
    [InlineData("production/61", "production/60", true)]
    [InlineData("production/60", "production/60", true)]
    [InlineData("production/59", "production/60", false)]
    [InlineData("production/61", "tv:production/60", false)]
    [InlineData("production/61", null, false)]
    public void Closes_ShouldNeedTheSameTrackAndAReleaseThatIsNotOlder(string submitted, string rejected, bool closes)
        => StoreVersionStates.Closes(StoreKind.Google, submitted, rejected).Should().Be(closes);

    [Fact]
    public void States_ShouldBeReadPerStore()
    {
        StoreVersionStates.RejectionOf(StoreKind.Google, "NOT_APPROVED").Should().Be(RejectionKind.Rejected);
        StoreVersionStates.RejectionOf(StoreKind.Apple, "NOT_APPROVED").Should().BeNull();
        StoreVersionStates.RejectionOf(StoreKind.Google, "REJECTED").Should().BeNull();
        StoreVersionStates.ReachedReview(StoreKind.Google, "PUBLISHED").Should().BeFalse("internal releases are published without a review");
        StoreVersionStates.Closes(StoreKind.Apple, "v2", "v1").Should().BeTrue();
        StoreVersionStates.Label(StoreKind.Google, "tv:production/60", "2.4.0", "60").Should().Be("2.4.0 (60, tv:production)");
        StoreVersionStates.Label(StoreKind.Apple, "v1", "1.4", "52").Should().Be("1.4");
    }

    [Fact]
    public void Changes_ShouldSupersedeWhatIsGoneOrReplaced_ButOnlyWhenItWasKnown()
    {
        // Arrange
        List<PlayTrackReleases> tracks =
        [
            new("production", [new("2.0", ["20"], "PUBLISHED"), new("1.9", ["19"], "NOT_APPROVED"), new("1.8", ["18"], "NOT_APPROVED")]),
            new("beta", [new(null, ["21"], "NOT_APPROVED")]),
        ];

        // Act
        var changes = PlayReleaseChanges.Of(5, tracks, [Known("production/19", "IN_REVIEW"), Known("production/10", "PUBLISHED"), Known("alpha/3", "IN_REVIEW")]);

        // Assert
        changes.Select(c => (c.ExternalVersionId, c.State)).Should().BeEquivalentTo(
        [
            ("production/20", "PUBLISHED"),
            ("production/19", "SUPERSEDED"),
            ("beta/21", "NOT_APPROVED"),
            ("production/10", "SUPERSEDED"),
        ], "alpha was not read, and 1.8 was already replaced when it was first seen");
        changes.Single(c => c.ExternalVersionId == "beta/21").VersionString.Should().Be("21");
    }

    [Fact]
    public void Changes_ShouldNotSupersedeMissingReleasesOfACutList()
    {
        var releases = Enumerable.Range(100, PlayReleaseStates.MaxReleasesPerTrack).Select(c => new PlayReleaseRecord("r", [c.ToString()], "PUBLISHED")).ToList();

        PlayReleaseChanges.Of(5, [new PlayTrackReleases("internal", releases)], [Known("internal/1", "PUBLISHED")]).Should().NotContain(c => c.State == PlayReleaseStates.Superseded);
    }

    [Theory]
    [InlineData(400, "POST https://x/edits/1:commit (400): Some of the Android App Bundle uploads are not completed yet.", true)]
    [InlineData(400, "POST https://x/edits/1:commit (400): Changes cannot be sent for review automatically.", false)]
    [InlineData(403, "App Bundle uploads are not completed yet", false)]
    public void IsBundleProcessing_ShouldMatchOnlyTheUnfinishedUpload(int status, string message, bool expected)
        => GoogleContentGateway.IsBundleProcessing(new StoreCallException(message, status, false)).Should().Be(expected);
}
