using FluentAssertions;
using Storeasy.Application.Dtos.MsStoreDtos;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.MsStore;
using Storeasy.Domain.Assets;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Intake;
using System.Text.Json.Nodes;

namespace Storeasy.UnitTests.UtilsTests;

[Trait("Utils Unit Tests", "Microsoft Store: re-creating a draft with its content.")]
public class MsDraftRecreationTests
{
    private const string _entry = "packages/7_app_1.1.0.0_x64.msix";

    private static JsonObject Published() => JsonNode.Parse("""
    {
      "id": "100",
      "status": "Published",
      "applicationCategory": "Productivity",
      "notesForCertification": "",
      "pricing": { "priceId": "Free", "trialPeriod": "NoFreeTrial" },
      "visibility": "Public",
      "targetPublishMode": "Immediate",
      "listings": {
        "en-us": {
          "baseListing": {
            "title": "Pusula",
            "description": "Old description",
            "releaseNotes": "First release",
            "images": [ { "fileName": "shot1.png", "fileStatus": "Uploaded", "id": "11", "imageType": "Screenshot" } ]
          },
          "platformOverrides": {}
        }
      },
      "applicationPackages": [ { "fileName": "app_1.0.0.0_x64.msix", "fileStatus": "Uploaded", "id": "21", "version": "1.0.0.0", "architecture": "x64" } ],
      "packageDeliveryOptions": { "packageRollout": { "isPackageRollout": false, "packageRolloutPercentage": 0, "packageRolloutStatus": "PackageRolloutNotStarted", "fallbackSubmissionId": "0" }, "isMandatoryUpdate": false }
    }
    """)!.AsObject();

    /// <summary>
    /// The published submission with new texts, a Turkish listing, an image and a package that were never published.
    /// </summary>
    private static JsonObject Draft()
    {
        var draft = Published();

        draft["id"] = "200";
        draft["status"] = "PendingCommit";
        draft["notesForCertification"] = "test account: demo / secret";
        draft["listings"]!["en-us"]!["baseListing"]!["releaseNotes"] = "Faster start";
        draft["listings"]!["en-us"]!["baseListing"]!["images"]!.AsArray().Add(new JsonObject { ["fileName"] = "images/9_shot2.png", ["fileStatus"] = "Uploaded", ["id"] = "12", ["imageType"] = "Screenshot" });
        draft["listings"]!["tr-tr"] = new JsonObject { ["baseListing"] = new JsonObject { ["title"] = "Pusula", ["description"] = "Yeni açıklama", ["images"] = new JsonArray() }, ["platformOverrides"] = new JsonObject() };
        draft["applicationPackages"]!.AsArray().Add(new JsonObject { ["fileName"] = _entry, ["fileStatus"] = "Uploaded", ["id"] = "22", ["version"] = "1.1.0.0", ["architecture"] = "x64" });

        return draft;
    }

    private static MsDraftFile Package(bool stored = true) => new() { FileName = _entry, IsPackage = true, Version = "1.1.0.0", EntryName = stored ? _entry : null, ObjectKey = stored ? "org/1/app.msix" : null };

    private static MsDraftFile Image(bool stored = true) => new() { FileName = "images/9_shot2.png", EntryName = stored ? "images/9_shot2.png" : null, ObjectKey = stored ? "org/1/shot2.png" : null };

    private static MsChangePlanDto Plan(JsonObject draft, JsonObject published, MsRecreateDraftDto choice = null, MsPendingSubmissionInfo pending = null, params MsDraftFile[] files)
    {
        var content = new MsContentDto { Kind = MsProductKind.Msix, Target = MsSubmissionTarget.App, ProductId = "9NBLGGH4R315", SubmissionId = draft == null ? "100" : "200", SubmissionIsPending = draft != null, PublishedDocument = published, PublishedSubmissionId = published == null ? null : "100" };

        MsContentReader.Fill(content, draft ?? published, MsSubmissionTarget.App);

        var context = new MsPlanContext { Kind = MsProductKind.Msix, ProductId = "9NBLGGH4R315", FirstSubmissionDone = published != null, Pending = pending, DraftFiles = files };

        return MsChangePlanner.Plan(5, content, new MsChangeInputDto { Kind = MsChangeKind.RecreateDraft, Recreate = choice }, context);
    }

    private static List<string> Files(JsonObject submission, string status = null)
        => [.. submission["applicationPackages"]!.AsArray().Where(p => status == null || p!["fileStatus"]!.GetValue<string>() == status).Select(p => p!["fileName"]!.GetValue<string>())];

    [Fact]
    public void UnpublishedFiles_ShouldBeOnlyTheFilesThePublishedSubmissionDoesNotHave()
    {
        var all = MsDraftCarryOver.UnpublishedFiles(Draft(), Published(), MsSubmissionTarget.App, new MsRecreateDraftDto());
        var none = MsDraftCarryOver.UnpublishedFiles(Draft(), Published(), MsSubmissionTarget.App, new MsRecreateDraftDto { Packages = false, Images = false });

        all.Select(f => (f.FileName, f.IsPackage, f.Version)).Should().BeEquivalentTo([(_entry, true, "1.1.0.0"), ("images/9_shot2.png", false, null)]);
        none.Should().BeEmpty();
    }

    [Fact]
    public void Preview_ShouldTakeEverythingOver_AndUploadUnpublishedFilesAgain()
    {
        var result = MsDraftCarryOver.Preview(Draft(), Published(), MsSubmissionTarget.App, new MsRecreateDraftDto { RemovePackageFileNames = ["app_1.0.0.0_x64.msix"] }, [Package(), Image()]);

        result["listings"]!["en-us"]!["baseListing"]!["releaseNotes"]!.GetValue<string>().Should().Be("Faster start");
        result["listings"]!["tr-tr"]!["baseListing"]!["description"]!.GetValue<string>().Should().Be("Yeni açıklama");
        result["notesForCertification"]!.GetValue<string>().Should().Be("test account: demo / secret");
        Files(result, "PendingDelete").Should().Equal("app_1.0.0.0_x64.msix");
        Files(result, "PendingUpload").Should().Equal(_entry);

        var images = result["listings"]!["en-us"]!["baseListing"]!["images"]!.AsArray();

        images.Select(i => i!["fileStatus"]!.GetValue<string>()).Should().Equal("Uploaded", "PendingUpload");
        images[1]!["id"].Should().BeNull("the deleted draft's file cannot be referenced");
    }

    [Fact]
    public void Write_ShouldGiveTheSameDocument_WhenAJobRunsItAgain()
    {
        var choice = new MsRecreateDraftDto { RemovePackageFileNames = ["app_1.0.0.0_x64.msix"] };
        MsDraftFile[] files = [Package(), Image()];
        var once = MsDraftCarryOver.Preview(Draft(), Published(), MsSubmissionTarget.App, choice, files);
        var twice = once.DeepClone().AsObject();

        MsDraftCarryOver.Write(twice, Draft(), MsSubmissionTarget.App, choice, files);

        JsonNode.DeepEquals(once, twice).Should().BeTrue();
    }

    [Fact]
    public void Preview_ShouldLeaveThePublishedContent_WhenNothingIsTakenOver()
    {
        var choice = new MsRecreateDraftDto { Listings = false, Images = false, Pricing = false, Metadata = false, Packages = false };

        var result = MsDraftCarryOver.Preview(Draft(), Published(), MsSubmissionTarget.App, choice, []);

        MsSubmissionJson.ContentHash(result).Should().Be(MsSubmissionJson.ContentHash(Preview(Published(), choice)));

        static JsonObject Preview(JsonObject same, MsRecreateDraftDto choice) => MsDraftCarryOver.Preview(same, same, MsSubmissionTarget.App, choice, []);
    }

    [Fact]
    public void Preview_ShouldMatchFilesByNameAndVersion_WhenTheStoreGaveTheCopyNewIds()
    {
        var draft = Draft();

        draft["applicationPackages"]![0]!["id"] = "921";
        draft["applicationPackages"]![1]!["id"] = "922";
        draft["listings"]!["en-us"]!["baseListing"]!["images"]![0]!["id"] = "911";
        draft["listings"]!["en-us"]!["baseListing"]!["images"]![1]!["id"] = "912";

        var files = MsDraftCarryOver.UnpublishedFiles(draft, Published(), MsSubmissionTarget.App, new MsRecreateDraftDto());

        files.Select(f => f.FileName).Should().BeEquivalentTo([_entry, "images/9_shot2.png"]);
    }

    [Fact]
    public void Plan_ShouldShowWhatIsKeptUploadedAgainRemovedAndLost()
    {
        var plan = Plan(Draft(), Published(), new MsRecreateDraftDto { RemovePackageFileNames = ["app_1.0.0.0_x64.msix"] }, null, Package(), Image(stored: false));

        plan.Blocked.Should().BeFalse();
        plan.RequiredPermission.Should().Be(OrgPermission.EditContent);
        plan.CreatesSubmission.Should().BeTrue();
        plan.Calls.Select(c => c.Method).Should().StartWith(["DELETE", "POST", "PUT"]);
        plan.Calls.Should().NotContain(c => c.Path.Contains("commit"));
        plan.Items.Should().Contain(i => i.Group == MsDraftCarryOver.Submission && i.Before == "200" && i.After == null);
        plan.Items.Should().Contain(i => i.Group == MsDraftCarryOver.Kept && i.Field == "whatsNew" && i.Locale == "en-us" && i.After == "Faster start");
        plan.Items.Should().Contain(i => i.Group == MsDraftCarryOver.Reuploaded && i.Field == "package" && i.Before.Contains("1.1.0.0"));
        plan.Items.Should().Contain(i => i.Group == MsDraftCarryOver.Removed && i.Field == "package" && i.Before.Contains("1.0.0.0"));
        plan.Items.Should().Contain(i => i.Group == MsDraftCarryOver.Lost && i.Field == "Screenshot" && i.After == null);
        plan.Warnings.Should().Contain(w => w.Key == MessageKey.MsWarnImageMissing && w.Field == "images/9_shot2.png");
        plan.Items.Should().NotContain(i => (i.Before ?? string.Empty).Contains("secret") || (i.After ?? string.Empty).Contains("secret"), "certification notes may hold a test account");
    }

    [Fact]
    public void Plan_ShouldSayBeforeApproval_WhenAPackageWillBeMissing()
    {
        var plan = Plan(Draft(), Published(), null, null, Package(stored: false), Image());

        plan.Blocked.Should().BeFalse();
        plan.Warnings.Should().Contain(w => w.Key == MessageKey.MsWarnPackageMissing && w.Field == _entry);
        plan.Items.Should().Contain(i => i.Group == MsDraftCarryOver.Lost && i.Field == "package" && i.Before.Contains("1.1.0.0"));
        plan.Items.Should().Contain(i => i.Group == MsDraftCarryOver.Kept && i.Field == "package" && i.Before.Contains("1.0.0.0"));
    }

    [Fact]
    public void Plan_ShouldBeAllowed_OnADraftThatWasChangedInPartnerCenter()
    {
        var plan = Plan(Draft(), Published(), null, new MsPendingSubmissionInfo { CreatedByStoreasy = true, ModifiedOutsideApi = true, ContentHash = "x" }, Package(), Image());

        plan.Blocked.Should().BeFalse();
    }

    [Fact]
    public void Plan_ShouldBeBlocked_WhenThereIsNothingToRecreateOrNothingToShip()
    {
        var inCertification = Draft();

        inCertification["status"] = "Certification";

        Plan(inCertification, Published()).BlockKey.Should().Be(MessageKey.MsSubmissionInProgress);
        Plan(null, Published()).BlockKey.Should().Be(MessageKey.MsNoPendingSubmission);
        Plan(Draft(), null).BlockKey.Should().Be(MessageKey.MsFirstSubmissionRequired);
        Plan(Draft(), Published(), new MsRecreateDraftDto { RemovePackageFileNames = ["app_1.0.0.0_x64.msix"] }, null, Package(stored: false)).BlockKey.Should().Be(MessageKey.MsNoPackageLeft);
        Plan(Draft(), Published(), new MsRecreateDraftDto { RemovePackageFileNames = ["other.msix"] }, null, Package()).BlockKey.Should().Be(MessageKey.MsAssetInvalid);
    }

    [Fact]
    public void Plan_ShouldKeepThePublishedPrice_WhenTheDraftIsOnPricingVersion2()
    {
        var draft = Draft();

        draft["pricing"]!["priceId"] = "Custom-990";

        var plan = Plan(draft, Published(), null, null, Package(), Image());

        plan.Warnings.Should().Contain(w => w.Key == MessageKey.MsWarnPriceNotCarried);
        plan.Items.Should().Contain(i => i.Group == MsDraftCarryOver.Lost && i.Field == "priceId" && i.After == "Free");
    }

    [Fact]
    public void OutcomeHash_ShouldChange_WhenAStoredFileIsGone()
    {
        var approved = Plan(Draft(), Published(), null, null, Package(), Image());
        var later = Plan(Draft(), Published(), null, null, Package(stored: false), Image());

        MsChangePlanner.OutcomeHash(approved).Should().Be(MsChangePlanner.OutcomeHash(Plan(Draft(), Published(), null, null, Package(), Image())));
        MsChangePlanner.OutcomeHash(later).Should().NotBe(MsChangePlanner.OutcomeHash(approved));
        later.BaseHash.Should().Be(approved.BaseHash, "the store content is the same");
    }

    [Fact]
    public void IsUntouchedCopy_ShouldRecognizeOnlyTheStoresOwnCopy()
    {
        var copy = Published();

        copy["id"] = "300";
        copy["status"] = "PendingCommit";
        copy["fileUploadUrl"] = "https://blob.example.com/x?sig=abc";
        copy["packageDeliveryOptions"] = null;

        MsDraftCarryOver.IsUntouchedCopy(copy, Published()).Should().BeTrue();
        MsDraftCarryOver.IsUntouchedCopy(Draft(), Published()).Should().BeFalse();
    }

    [Fact]
    public void Candidates_ShouldPreferTheAsset_ThenTheIntakePackageOfTheSameNameOrVersion()
    {
        var file = new MsDraftFile { FileName = _entry, IsPackage = true, Version = "1.1.0.0", Architecture = "x64" };
        var fromPartnerCenter = new MsDraftFile { FileName = "Uploaded by hand.msix", IsPackage = true, Version = "1.1.0.0", Architecture = "x64" };
        var asset = new Asset { Id = 7, FileName = "app_1.1.0.0_x64.msix", ObjectKey = "assets/7" };
        var session = new ArtifactSession { Id = 3, FileName = "app_1.1.0.0_x64.msix", Sha256 = "aa", ObjectKey = "sessions/3", Package = new ArtifactPackageInfo { VersionName = "1.1.0.0" } };
        var otherVersion = new ArtifactSession { Id = 4, FileName = "app_1.2.0.0_x64.msix", Sha256 = "bb", ObjectKey = "sessions/4", Package = new ArtifactPackageInfo { VersionName = "1.2.0.0" } };

        MsDraftFiles.Candidates(file, [file], [asset], [session, otherVersion]).First().Should().Be((_entry, "assets/7"));
        MsDraftFiles.Candidates(file, [file], [], [session, otherVersion]).Select(c => c.ObjectKey).Distinct().Should().Equal("sessions/3");
        MsDraftFiles.Candidates(fromPartnerCenter, [fromPartnerCenter], [], [session, otherVersion]).Select(c => c.ObjectKey).Should().Equal("sessions/3");
        MsDraftFiles.Candidates(fromPartnerCenter, [fromPartnerCenter], [], [otherVersion]).Should().BeEmpty();
    }
}
