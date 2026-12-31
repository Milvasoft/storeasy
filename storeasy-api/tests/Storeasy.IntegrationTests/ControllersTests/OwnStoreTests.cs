using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Milvasoft.Components.Rest.MilvaResponse;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using SkiaSharp;
using Storeasy.Application.Dtos.IntakeDtos;
using Storeasy.Application.Dtos.MarketingDtos;
using Storeasy.Application.Dtos.StorefrontDtos;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Models;
using Storeasy.Domain.Enums;
using Storeasy.Infrastructure.Intake;
using Storeasy.IntegrationTests.TestBase;
using System.Net;
using System.Text.Json;

namespace Storeasy.IntegrationTests.ControllersTests;

[Collection(nameof(StoreasyApiCollection))]
[Trait("Controller Integration Tests", "The organization's own store: the store and its apps, publishing uploaded APK packages, the public pages, who sees what, and downloads.")]
public class OwnStoreTests(StoreasyApiFactory factory) : IntakeTestBase(factory)
{
    private const string _store = "ownstore";
    private const string _pages = "storepages";

    private sealed record Shop(Org Org, string Slug, HttpClient Uploader);

    /// <summary>
    /// An organization with an open store. The test server is multi tenant, so the organization is allowed first.
    /// </summary>
    private async Task<Shop> ShopAsync(bool isOpen = true)
    {
        var org = await NewOrgAsync();
        var slug = $"kuzey-{TestApi.Unique()}".ToLowerInvariant();

        await AllowAsync(org.OrganizationId);

        var (http, store) = await SaveStoreAsync(org, slug, isOpen);

        http.StatusCode.Should().Be(HttpStatusCode.OK, store.MessagesToString());

        return new Shop(org, slug, TokenClient(await PatAsync(org.Owner, org.OrganizationId)));
    }

    private Task AllowAsync(int organizationId) => _factory.WithServiceAsync<StorefrontOptions, int>(options =>
    {
        lock (options.Organizations)
            options.Organizations.Add(organizationId);

        return Task.FromResult(0);
    });

    private static Task<(HttpResponseMessage Http, Response<StorefrontDto> Body)> SaveStoreAsync(Org org, string slug, bool isOpen, TestUser user = null)
        => (user ?? org.Owner).Client.PutAsync<StorefrontDto>(_store, new { organizationId = org.OrganizationId, slug, title = "Kuzey Store", description = "Our apps", isOpen });

    private static async Task<StorefrontAppDto> AddAppAsync(Shop shop, string name, StorefrontVisibility visibility = StorefrontVisibility.Public, int? appId = null)
    {
        var (http, app) = await shop.Org.Owner.Client.PutAsync<StorefrontAppDto>($"{_store}/app", new { organizationId = shop.Org.OrganizationId, appId, name, summary = "One line", description = "Longer text", visibility });

        http.StatusCode.Should().Be(HttpStatusCode.OK, app.MessagesToString());

        return app.Data;
    }

    private async Task<long> UploadApkAsync(Shop shop, int appId, byte[] apk)
    {
        var (sessionId, _, _) = await UploadAsync(shop.Uploader, appId, "app.apk", apk);
        var session = await WaitForSessionAsync(sessionId);

        session.Status.Should().Be(ArtifactSessionStatus.Held, session.StatusDescription);

        return sessionId;
    }

    private static Task<(HttpResponseMessage Http, Response<StorefrontReleaseDto> Body)> PublishAsync(Shop shop, int id, long sessionId, string notes = "First", TestUser user = null)
        => (user ?? shop.Org.Owner).Client.PostAsync<StorefrontReleaseDto>($"{_store}/release", new { organizationId = shop.Org.OrganizationId, storefrontAppId = id, sessionId, notes });

    /// <summary>
    /// An app in the store with version 10 published.
    /// </summary>
    private async Task<(StorefrontAppDto App, StorefrontReleaseDto Release, string Package, byte[] Certificate)> PublishedAsync(Shop shop, string name = "Pusula", StorefrontVisibility visibility = StorefrontVisibility.Public)
    {
        var app = await AddAppAsync(shop, name, visibility);
        var package = $"com.kuzey.a{TestApi.Unique()}".ToLowerInvariant();
        var certificate = ApkFactory.Certificate();
        var (http, release) = await PublishAsync(shop, app.Id, await UploadApkAsync(shop, app.AppId, ApkFactory.Apk(package, 10, certificate)));

        http.StatusCode.Should().Be(HttpStatusCode.OK, release.MessagesToString());

        return (app, release.Data, package, certificate);
    }

    private static byte[] Icon()
    {
        using var bitmap = new SKBitmap(512, 512);

        bitmap.Erase(new SKColor(0x46, 0x36, 0xFF));

        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 90);

        return data.ToArray();
    }

    private HttpClient Visitor() => _factory.CreateClientWithAddress();

    private static async Task<StorefrontAppDetailDto> DetailAsync(Shop shop, int id)
        => (await shop.Org.Owner.Client.GetAsync<StorefrontAppDetailDto>($"{_store}/app?organizationId={shop.Org.OrganizationId}&storefrontAppId={id}")).Body.Data;

    private static Task<(HttpResponseMessage Http, Response<StorefrontPageAppDetailDto> Body)> PageAsync(HttpClient client, string store, string app, string key = null)
        => client.GetAsync<StorefrontPageAppDetailDto>($"{_pages}/app?store={store}&app={app}&key={key}");

    private static Task<(HttpResponseMessage Http, Response<StorefrontDownloadDto> Body)> DownloadAsync(HttpClient client, string store, string app, string key = null)
        => client.PostAsync<StorefrontDownloadDto>($"{_pages}/download", new { store, app, key });

    [Fact]
    public async Task Store_ShouldNeedPermissionAnAllowedOrganizationAndAFreeAddress()
    {
        // Arrange
        var shop = await ShopAsync();
        var other = await NewOrgAsync();
        var editor = await MemberAsync(shop.Org, OrgRole.Editor);

        // Act
        var (before, overview) = await other.Owner.Client.GetAsync<StorefrontOverviewDto>($"{_store}?organizationId={other.OrganizationId}");
        var (notAllowed, notAllowedBody) = await SaveStoreAsync(other, $"x-{shop.Slug}", true);
        await AllowAsync(other.OrganizationId);
        var (taken, _) = await SaveStoreAsync(other, shop.Slug, true);
        var (invalid, invalidBody) = await SaveStoreAsync(other, "Büyük Harf", true);
        var (byEditor, _) = await SaveStoreAsync(shop.Org, shop.Slug, false, editor);
        var (closed, closedBody) = await SaveStoreAsync(shop.Org, shop.Slug, false);

        // Assert
        before.StatusCode.Should().Be(HttpStatusCode.OK);
        overview.Data.Store.Should().BeNull();
        overview.Data.CanCreate.Should().BeFalse();
        notAllowed.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        Keys(notAllowedBody).Should().Contain(MessageKey.StorefrontNotAllowed);
        taken.StatusCode.Should().Be(HttpStatusCode.Conflict);
        invalidBody.IsSuccess.Should().BeFalse();
        invalid.StatusCode.Should().NotBe(HttpStatusCode.OK);
        byEditor.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        closed.StatusCode.Should().Be(HttpStatusCode.OK);
        closedBody.Data.IsOpen.Should().BeFalse();
        closedBody.Data.Url.Should().EndWith($"/store/{shop.Slug}");
    }

    [Fact]
    public async Task AppWithoutAnyStore_ShouldBePublishedAndDownloaded()
    {
        // Arrange
        var shop = await ShopAsync();

        // Act
        var (app, release, package, _) = await PublishedAsync(shop, "Çağrı Defteri");
        var visitor = Visitor();
        var (_, page) = await visitor.GetAsync<StorefrontPageDto>($"{_pages}?store={shop.Slug}");
        var (_, detail) = await PageAsync(visitor, shop.Slug, app.Slug);
        var (_, first) = await DownloadAsync(visitor, shop.Slug, app.Slug);
        var (_, second) = await DownloadAsync(visitor, shop.Slug, app.Slug);
        var (_, overview) = await shop.Org.Owner.Client.GetAsync<StorefrontOverviewDto>($"{_store}?organizationId={shop.Org.OrganizationId}");
        var (_, marketing) = await shop.Org.Owner.Client.GetAsync<MarketingOverviewDto>($"marketing/overview?organizationId={shop.Org.OrganizationId}&from={DateTime.UtcNow.AddDays(-6):yyyy-MM-dd}&to={DateTime.UtcNow:yyyy-MM-dd}");

        // Assert
        app.Slug.Should().Be("cagri-defteri");
        page.Data.IsMember.Should().BeFalse();
        page.Data.Apps.Should().ContainSingle().Which.Name.Should().Be("Çağrı Defteri");
        detail.Data.PackageName.Should().Be(package);
        detail.Data.MinSdk.Should().Be(24);
        detail.Data.Signer.Should().HaveLength(64);
        detail.Data.Releases.Should().ContainSingle().Which.Notes.Should().Be("First");
        first.Data.FileName.Should().Be("cagri-defteri-1.0.0.apk");
        first.Data.Url.Should().Contain("type=application%2Fvnd.android.package-archive");
        first.Data.Sha256.Should().Be(release.Sha256);
        second.IsSuccess.Should().BeTrue();
        overview.Data.Apps.Should().ContainSingle().Which.Downloads.Should().Be(2);
        marketing.Data.Projects.Single(p => p.AppId == app.AppId).Figures.Downloads.Value.Should().Be(2);
    }

    [Fact]
    public async Task Publish_ShouldRefuseWhatPhonesWouldNotInstallAsAnUpdate()
    {
        // Arrange
        var shop = await ShopAsync();
        var (app, _, package, certificate) = await PublishedAsync(shop);
        var editor = await MemberAsync(shop.Org, OrgRole.Editor);
        var same = await UploadApkAsync(shop, app.AppId, ApkFactory.Apk(package, 10, certificate));
        var unsigned = await UploadApkAsync(shop, app.AppId, ApkFactory.Apk(package, 11, null));
        var otherKey = await UploadApkAsync(shop, app.AppId, ApkFactory.Apk(package, 11, ApkFactory.Certificate()));
        var rotated = await UploadApkAsync(shop, app.AppId, ApkFactory.Apk(package, 12, ApkFactory.Certificate(), "1.2.0", replaced: certificate));
        var (otherPackage, _, _) = await UploadAsync(shop.Uploader, app.AppId, "app.apk", ApkFactory.Apk("com.kuzey.other", 13, certificate));
        var (bundle, _, _) = await UploadAsync(shop.Uploader, app.AppId, "app.aab", PackageFactory.Aab(package, 14));

        // Act
        var (sameHttp, sameBody) = await PublishAsync(shop, app.Id, same);
        var (_, unsignedBody) = await PublishAsync(shop, app.Id, unsigned);
        var (_, otherKeyBody) = await PublishAsync(shop, app.Id, otherKey);
        var (byEditor, _) = await PublishAsync(shop, app.Id, rotated, user: editor);
        var otherSession = await WaitForSessionAsync(otherPackage);
        var (_, otherPackageBody) = await PublishAsync(shop, app.Id, otherPackage);
        var bundleSession = await WaitForSessionAsync(bundle);
        var (_, bundleBody) = await PublishAsync(shop, app.Id, bundle);
        var (rotatedHttp, rotatedBody) = await PublishAsync(shop, app.Id, rotated, "Rotated");

        // Assert
        sameHttp.StatusCode.Should().Be(HttpStatusCode.Conflict);
        Keys(sameBody).Should().Contain(MessageKey.StorefrontVersionNotHigher);
        sameBody.MessagesToString().Should().Contain("10");
        Keys(unsignedBody).Should().Contain(MessageKey.StorefrontPackageUnsigned);
        Keys(otherKeyBody).Should().Contain(MessageKey.StorefrontSignerMismatch);
        byEditor.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        otherSession.Status.Should().Be(ArtifactSessionStatus.Rejected);
        Keys(otherPackageBody).Should().Contain(MessageKey.StorefrontPackageMismatch);
        bundleSession.Status.Should().Be(ArtifactSessionStatus.Rejected);
        Keys(bundleBody).Should().Contain(MessageKey.StorefrontPackageNotReady);
        rotatedHttp.StatusCode.Should().Be(HttpStatusCode.OK, rotatedBody.MessagesToString());
        (await DetailAsync(shop, app.Id)).App.Current.VersionCode.Should().Be(12);
    }

    [Fact]
    public async Task Visibility_ShouldDecideWhoOpensAnApp()
    {
        // Arrange
        var shop = await ShopAsync();
        var (open, _, _, _) = await PublishedAsync(shop, "Open app");
        var (link, _, _, _) = await PublishedAsync(shop, "Link app", StorefrontVisibility.Link);
        var (members, _, _, _) = await PublishedAsync(shop, "Members app", StorefrontVisibility.Members);
        await AddAppAsync(shop, "Nothing published");
        var stranger = (await NewOrgAsync()).Owner.Client;
        var member = (await MemberAsync(shop.Org, OrgRole.Viewer)).Client;
        var key = (await DetailAsync(shop, link.Id)).App.ShareKey;
        var visitor = Visitor();

        // Act
        var (_, visitorPage) = await visitor.GetAsync<StorefrontPageDto>($"{_pages}?store={shop.Slug}");
        var (_, strangerPage) = await stranger.GetAsync<StorefrontPageDto>($"{_pages}?store={shop.Slug}");
        var (_, memberPage) = await member.GetAsync<StorefrontPageDto>($"{_pages}?store={shop.Slug}");
        var (noKey, _) = await PageAsync(visitor, shop.Slug, link.Slug);
        var (wrongKey, _) = await DownloadAsync(visitor, shop.Slug, link.Slug, "wrong");
        var (withKey, _) = await DownloadAsync(visitor, shop.Slug, link.Slug, key);
        var (membersOnly, membersOnlyBody) = await PageAsync(visitor, shop.Slug, members.Slug);
        var (missing, missingBody) = await PageAsync(visitor, shop.Slug, "no-such-app");
        var (memberOpens, _) = await DownloadAsync(member, shop.Slug, members.Slug);
        var (_, renewed) = await shop.Org.Owner.Client.PostAsync<StorefrontAppDto>($"{_store}/app/link", new { organizationId = shop.Org.OrganizationId, storefrontAppId = link.Id });
        var (oldKey, _) = await PageAsync(visitor, shop.Slug, link.Slug, key);
        await SaveStoreAsync(shop.Org, shop.Slug, false);
        var (closedPage, _) = await visitor.GetAsync<StorefrontPageDto>($"{_pages}?store={shop.Slug}");
        var (closedApp, _) = await PageAsync(visitor, shop.Slug, open.Slug);
        var (closedMember, _) = await member.GetAsync<StorefrontPageDto>($"{_pages}?store={shop.Slug}");

        // Assert
        visitorPage.Data.Apps.Select(a => a.Name).Should().Equal("Open app");
        strangerPage.Data.Apps.Select(a => a.Name).Should().Equal("Open app");
        strangerPage.Data.IsMember.Should().BeFalse();
        memberPage.Data.Apps.Select(a => a.Name).Should().Equal("Members app", "Open app");
        noKey.StatusCode.Should().Be(HttpStatusCode.NotFound);
        wrongKey.StatusCode.Should().Be(HttpStatusCode.NotFound);
        withKey.StatusCode.Should().Be(HttpStatusCode.OK);
        membersOnly.StatusCode.Should().Be(HttpStatusCode.NotFound);
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
        Keys(membersOnlyBody).Should().Equal(Keys(missingBody));
        memberOpens.StatusCode.Should().Be(HttpStatusCode.OK);
        renewed.Data.ShareKey.Should().NotBe(key);
        oldKey.StatusCode.Should().Be(HttpStatusCode.NotFound);
        closedPage.StatusCode.Should().Be(HttpStatusCode.NotFound);
        closedApp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        closedMember.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Releases_ShouldKeepTheirPackageGoBackAndLeave()
    {
        // Arrange
        var shop = await ShopAsync();
        var client = shop.Org.Owner.Client;
        var (app, first, package, certificate) = await PublishedAsync(shop);
        var next = await UploadApkAsync(shop, app.AppId, ApkFactory.Apk(package, 11, certificate, "1.1.0"));
        var waiting = (await DetailAsync(shop, app.Id)).App.Waiting;
        var (_, second) = await PublishAsync(shop, app.Id, next, "Second");
        await _factory.DbAsync(db => db.ArtifactSessions.Where(s => s.AppId == app.AppId).ExecuteUpdateAsync(s => s.SetProperty(x => x.StartDate, DateTime.UtcNow.AddDays(-90))));

        // Act
        await _factory.WithServiceAsync<IntakeCleaner, int>(cleaner => cleaner.RunAsync(CancellationToken.None));
        var (inUse, inUseBody) = await SendAsync<long>(client, HttpMethod.Delete, "artifacts/session", new { organizationId = shop.Org.OrganizationId, sessionId = next });
        var (_, back) = await client.PutAsync<StorefrontReleaseDto>($"{_store}/release", new { organizationId = shop.Org.OrganizationId, releaseId = first.Id, makeCurrent = true });
        var (_, afterBack) = await PageAsync(Visitor(), shop.Slug, app.Slug);
        await SendAsync<int>(client, HttpMethod.Delete, $"{_store}/release", new { organizationId = shop.Org.OrganizationId, releaseId = first.Id });
        var (gone, _) = await PageAsync(Visitor(), shop.Slug, app.Slug);
        await SendAsync<int>(client, HttpMethod.Delete, $"{_store}/release", new { organizationId = shop.Org.OrganizationId, releaseId = second.Data.Id });
        var emptied = await DetailAsync(shop, app.Id);
        var (removed, _) = await SendAsync<int>(client, HttpMethod.Delete, $"{_store}/app", new { organizationId = shop.Org.OrganizationId, storefrontAppId = app.Id });

        // Assert
        waiting.SessionId.Should().Be(next);
        (await _factory.DbAsync(db => db.ArtifactSessions.AsNoTracking().Where(s => s.AppId == app.AppId).Select(s => s.PackageDeleted).ToListAsync())).Should().NotContain(true);
        inUse.StatusCode.Should().Be(HttpStatusCode.Conflict);
        Keys(inUseBody).Should().Contain(MessageKey.StorefrontPackageInUse);
        back.Data.IsCurrent.Should().BeTrue();
        back.Data.Notes.Should().Be("First");
        afterBack.Data.VersionCode.Should().Be(10);
        afterBack.Data.Releases.Should().ContainSingle();
        gone.StatusCode.Should().Be(HttpStatusCode.NotFound);
        emptied.Releases.Should().BeEmpty();
        emptied.App.PackageName.Should().BeNull();
        emptied.Packages.Should().HaveCount(2);
        removed.StatusCode.Should().Be(HttpStatusCode.OK);
        (await _factory.DbAsync(db => db.Apps.AnyAsync(a => a.Id == app.AppId))).Should().BeTrue();
    }

    [Fact]
    public async Task Images_ShouldBeCheckedAndDeletedWhenReplaced()
    {
        // Arrange
        var shop = await ShopAsync();
        var app = await AddAppAsync(shop, "Pictures");
        var icon = await AssetAsync(shop.Org, Icon(), "icon.png", "image/png", AssetPurpose.StorefrontImage);
        var one = await AssetAsync(shop.Org, Png(200, 400, salt: 1), "1.png", "image/png", AssetPurpose.StorefrontImage);
        var two = await AssetAsync(shop.Org, Png(200, 400, salt: 2), "2.png", "image/png", AssetPurpose.StorefrontImage);
        var fake = await AssetAsync(shop.Org, "<script>"u8.ToArray(), "3.png", "image/png", AssetPurpose.StorefrontImage);
        var foreign = await AssetAsync(await NewOrgAsync(), Png(200, 400, salt: 3), "4.png", "image/png", AssetPurpose.StorefrontImage);

        Task<(HttpResponseMessage Http, Response<StorefrontAppDto> Body)> Save(object images) => shop.Org.Owner.Client.PutAsync<StorefrontAppDto>($"{_store}/app", images);

        // Act
        var (_, saved) = await Save(new { organizationId = shop.Org.OrganizationId, storefrontAppId = app.Id, name = "Pictures", visibility = 1, iconAssetId = icon, screenshotAssetIds = new[] { two, one } });
        var (_, kept) = await Save(new { organizationId = shop.Org.OrganizationId, storefrontAppId = app.Id, name = "Pictures", visibility = 1 });
        var (_, fakeBody) = await Save(new { organizationId = shop.Org.OrganizationId, storefrontAppId = app.Id, name = "Pictures", visibility = 1, screenshotAssetIds = new[] { fake } });
        var (_, foreignBody) = await Save(new { organizationId = shop.Org.OrganizationId, storefrontAppId = app.Id, name = "Pictures", visibility = 1, screenshotAssetIds = new[] { foreign } });
        var (_, fewer) = await Save(new { organizationId = shop.Org.OrganizationId, storefrontAppId = app.Id, name = "Pictures", visibility = 1, removeIcon = true, screenshotAssetIds = new[] { two } });

        // Assert
        saved.IsSuccess.Should().BeTrue(saved.MessagesToString());
        saved.Data.HasOwnIcon.Should().BeTrue();
        saved.Data.IconUrl.Should().Contain("/own-store/icon/");
        saved.Data.Screenshots.Select(s => s.AssetId).Should().Equal(two, one);
        kept.Data.HasOwnIcon.Should().BeTrue();
        kept.Data.Screenshots.Should().HaveCount(2);
        Keys(fakeBody).Should().Contain(MessageKey.StorefrontImageInvalid);
        Keys(foreignBody).Should().Contain(MessageKey.StorefrontImageInvalid);
        fewer.Data.HasOwnIcon.Should().BeFalse();
        fewer.Data.Screenshots.Select(s => s.AssetId).Should().Equal(two);
        (await _factory.DbAsync(db => db.Assets.Where(a => a.Id == one || a.Id == icon).CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Tools_ShouldPublishAnUploadedPackage()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var shop = await ShopAsync();
        var app = await AddAppAsync(shop, "From MCP");
        var session = await UploadApkAsync(shop, app.AppId, ApkFactory.Apk($"com.kuzey.m{TestApi.Unique()}".ToLowerInvariant(), 5, ApkFactory.Certificate()));
        var token = await PatAsync(shop.Org.Owner, shop.Org.OrganizationId);

        var http = _factory.CreateClient();
        await using var mcp = await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress, "/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" },
        }, http, NullLoggerFactory.Instance, ownsHttpClient: true), cancellationToken: ct);

        // Act
        var published = await mcp.CallToolAsync("own_store_release_publish", new Dictionary<string, object> { ["storefrontAppId"] = app.Id, ["sessionId"] = session, ["notes"] = "Hello" }, cancellationToken: ct);
        var read = await mcp.CallToolAsync("own_store_get", new Dictionary<string, object>(), cancellationToken: ct);

        // Assert
        var text = string.Join("\n", read.Content.OfType<TextContentBlock>().Select(c => c.Text));

        published.IsError.Should().NotBe(true, JsonSerializer.Serialize(published.Content));
        text.Should().Contain("From MCP").And.Contain("Hello");
    }
}
