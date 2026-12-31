using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Milvasoft.Components.Rest.MilvaResponse;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Storeasy.Application.Dtos.MarketingDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Marketing;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Registries;
using Storeasy.IntegrationTests.TestBase;
using Storeasy.IntegrationTests.TestBase.Fakes;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Storeasy.IntegrationTests.ControllersTests;

[Collection(nameof(StoreasyApiCollection))]
[Trait("Controller Integration Tests", "Marketing: the OpenPanel connection, the sites, the daily read of visits and Google Search results, the side by side overview and the project detail, over REST and MCP; against fakes.")]
public class MarketingTests(StoreasyApiFactory factory) : IntakeTestBase(factory)
{
    private const string _address = "https://stats.example.com/api";

    private static readonly DateOnly _yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

    private FakeOpenPanel OpenPanel => _factory.OpenPanel;

    private static string Text(CallToolResult result) => string.Join("\n", result.Content.OfType<TextContentBlock>().Select(c => c.Text));

    /// <summary>
    /// An organization with an app and a connected OpenPanel of three projects: the site of the app has visits (10 a day) and
    /// Google Search results up to three days ago, the second project has visits only (4 a day).
    /// </summary>
    private async Task<(Org Org, Record App, string Secret, string First, string Second)> SetupAsync()
    {
        var org = await NewOrgAsync();
        var (app, _) = await NewAppAsync(org, $"{Random.Shared.NextInt64(1000000000, 9999999999)}");
        var secret = $"sec_{Guid.NewGuid():N}";
        var first = $"mola-{TestApi.Unique()}";
        var second = $"studio-{TestApi.Unique()}";
        var days = Enumerable.Range(0, 60).Select(i => _yesterday.AddDays(-i)).ToList();

        OpenPanel.Projects[secret] = [new OpenPanelProject(first, "Mola", "kuzey", "https://mola.example/"), new OpenPanelProject(second, "Studio", "kuzey", null), new OpenPanelProject($"{first}-new", "Mola new", "kuzey", null)];
        OpenPanel.Traffic[first] = [.. days.Select(d => new OpenPanelTrafficDay(d, 10, 25, 0.4, 60))];
        OpenPanel.Traffic[second] = [.. days.Select(d => new OpenPanelTrafficDay(d, 4, 4, 1, 5))];
        OpenPanel.Search[first] = [.. days.Skip(2).Select(d => new OpenPanelSearchDay(d, 2, 20, 5))];

        var (http, connection) = await ConnectAsync(org.Owner, org, secret);

        http.StatusCode.Should().Be(HttpStatusCode.OK, connection.MessagesToString());

        return (org, app, secret, first, second);
    }

    private static Task<(HttpResponseMessage Http, Response<OpenPanelConnectionDto> Body)> ConnectAsync(TestUser user, Org org, string clientSecret, string baseUrl = _address, string clientId = "client-1")
        => user.Client.PutAsync<OpenPanelConnectionDto>("marketing/openpanel/connection", new { organizationId = org.OrganizationId, baseUrl, clientId, clientSecret });

    private static Task<(HttpResponseMessage Http, Response<MarketingSiteDto> Body)> SaveSiteAsync(TestUser user, Org org, string projectId, string name, int? appId = null, int? siteId = null, string url = null)
        => user.Client.PutAsync<MarketingSiteDto>("marketing/site", new { organizationId = org.OrganizationId, siteId, appId, name, url, projectId });

    private async Task SyncAsync(Org org)
    {
        await WaitForQueuedJobsAsync(org.OrganizationId, StoreJobKind.SyncMarketing);

        var (http, jobs) = await org.Owner.Client.PostAsync<List<long>>("marketing/sync", new { organizationId = org.OrganizationId });

        http.StatusCode.Should().Be(HttpStatusCode.OK, jobs.MessagesToString());

        foreach (var job in jobs.Data)
            await WaitForJobAsync(job);
    }

    private static async Task<MarketingOverviewDto> OverviewAsync(Org org, int days = 7)
        => (await org.Owner.Client.GetAsync<MarketingOverviewDto>($"marketing/overview?organizationId={org.OrganizationId}&days={days}")).Body.Data;

    [Fact]
    public async Task Connection_ShouldBeCheckedSealedAndKeptApartFromItsSecret()
    {
        // Arrange
        var (org, _, secret, first, _) = await SetupAsync();
        var editor = await MemberAsync(org, OrgRole.Editor);
        var empty = await NewOrgAsync();

        // Act
        var (editorHttp, _) = await ConnectAsync(editor, org, secret);
        var (wrongSecret, _) = await ConnectAsync(org.Owner, org, "sec_unknown");
        var (plainHttp, _) = await ConnectAsync(org.Owner, org, secret, "http://stats.example.com/api");
        var (privateAddress, _) = await ConnectAsync(org.Owner, org, secret, "https://127.0.0.1/api");
        var (movedWithoutSecret, _) = await ConnectAsync(org.Owner, org, null, "https://elsewhere.example.com/api");
        var (keptSecret, _) = await ConnectAsync(org.Owner, org, null, $"{_address}/");
        var (sourcesHttp, sources) = await org.Owner.Client.GetAsync<MarketingSourcesDto>($"marketing/sources?organizationId={org.OrganizationId}");
        var (_, projects) = await org.Owner.Client.GetAsync<List<OpenPanelProjectDto>>($"marketing/openpanel/projects?organizationId={org.OrganizationId}");
        var sealedSecret = await _factory.DbAsync(db => db.OpenPanelConnections.Where(c => c.OrganizationId == org.OrganizationId).Select(c => c.EncryptedSecret).SingleAsync());
        var audit = await _factory.DbAsync(db => db.StoreAuditLogs.AsNoTracking().Where(a => a.OrganizationId == org.OrganizationId && a.Action == AuditAction.OpenPanelConnectionSaved).ToListAsync());
        var (emptySync, _) = await empty.Owner.Client.PostAsync<List<long>>("marketing/sync", new { organizationId = empty.OrganizationId });
        var (emptyProjects, _) = await empty.Owner.Client.GetAsync<List<OpenPanelProjectDto>>($"marketing/openpanel/projects?organizationId={empty.OrganizationId}");

        // Assert
        editorHttp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        wrongSecret.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        plainHttp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        privateAddress.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        movedWithoutSecret.StatusCode.Should().Be(HttpStatusCode.BadRequest, "the saved secret is never sent to another address");
        keptSecret.StatusCode.Should().Be(HttpStatusCode.OK);
        sourcesHttp.StatusCode.Should().Be(HttpStatusCode.OK);
        sources.Data.Connection.Should().BeEquivalentTo(new { BaseUrl = _address, ClientId = "client-1", Status = ConnectionStatus.Verified, LastVerifyError = (string)null }, o => o.ExcludingMissingMembers());
        JsonSerializer.Serialize(sources).Should().NotContain(secret);
        projects.Data.Should().HaveCount(3);
        projects.Data.Single(p => p.Id == first).Url.Should().Be("https://mola.example");
        Encoding.UTF8.GetString(sealedSecret).Should().NotContain(secret);
        audit.Should().HaveCount(2);
        JsonSerializer.Serialize(audit.Select(a => new { a.Summary, a.Details })).Should().NotContain(secret);
        emptySync.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        emptyProjects.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Sites_ShouldBeReadDaily_AndShownSideBySideWithTheApps()
    {
        // Arrange
        var (org, app, _, first, second) = await SetupAsync();

        // Act
        var (firstHttp, firstSite) = await SaveSiteAsync(org.Owner, org, first, "Mola site", app.AppId, url: "mola.example");
        var (secondHttp, secondSite) = await SaveSiteAsync(org.Owner, org, second, "Studio");
        await SyncAsync(org);
        await SyncAsync(org);
        var overview = await OverviewAsync(org);
        var (_, appDetail) = await org.Owner.Client.GetAsync<MarketingProjectDetailDto>($"marketing/project?organizationId={org.OrganizationId}&appId={app.AppId}&days=7");
        var (_, siteDetail) = await org.Owner.Client.GetAsync<MarketingProjectDetailDto>($"marketing/project?organizationId={org.OrganizationId}&siteId={secondSite.Data.Id}&days=7");
        var (neither, _) = await org.Owner.Client.GetAsync<MarketingProjectDetailDto>($"marketing/project?organizationId={org.OrganizationId}&days=7");
        var rows = await _factory.DbAsync(db => db.SiteTrafficDays.CountAsync(d => d.OrganizationId == org.OrganizationId));
        var jobs = await _factory.DbAsync(db => db.StoreJobs.AsNoTracking().Where(j => j.OrganizationId == org.OrganizationId && j.Kind == StoreJobKind.SyncMarketing).Select(j => j.Status).ToListAsync());

        // Assert
        firstHttp.StatusCode.Should().Be(HttpStatusCode.OK, firstSite.MessagesToString());
        firstSite.Data.Url.Should().Be("https://mola.example");
        firstSite.Data.DashboardUrl.Should().Be($"https://stats.example.com/kuzey/{first}");
        secondHttp.StatusCode.Should().Be(HttpStatusCode.OK, secondSite.MessagesToString());
        rows.Should().Be(120, "a second read updates the days it wrote before");
        jobs.Should().HaveCount(4).And.OnlyContain(s => s == StoreJobStatus.Succeeded, "the two reads queued by the two sites may run at the same time");
        overview.HasConnection.Should().BeTrue();
        overview.SearchThrough.Should().Be(_yesterday.AddDays(-2));
        overview.Totals.Visits.Value.Should().Be(98);
        overview.Totals.Visits.Previous.Should().Be(98);
        overview.Totals.SearchClicks.Value.Should().Be(10, "five of the seven days have arrived");
        overview.Totals.SearchClicks.Previous.Should().Be(10, "the missing days are left out of the previous period too");
        overview.Daily.Should().HaveCount(7);
        overview.Daily[^1].Visits.Should().Be(14);
        overview.Daily[^1].SearchClicks.Should().BeNull();
        overview.Projects.Select(p => p.Name).Should().Equal(overview.Projects[0].Name, "Studio");
        overview.Projects[0].AppId.Should().Be(app.AppId);
        overview.Projects[0].Figures.Visits.Value.Should().Be(70);
        overview.Projects[1].SiteId.Should().Be(secondSite.Data.Id);
        overview.Projects[1].Figures.SearchClicks.Value.Should().BeNull("the project has no Google Search data");
        appDetail.Data.Sites.Should().ContainSingle();
        appDetail.Data.Sites[0].Engagement.PagesPerVisit.Should().Be(2.5);
        appDetail.Data.Sites[0].Highlights.Queries.Should().ContainSingle(q => q.Name == "mola app" && q.Impressions == 80);
        appDetail.Data.Sites[0].Highlights.Referrers.Should().HaveCount(2);
        siteDetail.Data.Project.Figures.Visits.Value.Should().Be(28);
        siteDetail.Data.Sites[0].Highlights.Queries.Should().BeEmpty();
        neither.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        OpenPanel.Reads.Should().Contain($"traffic|{first}|{_yesterday.AddDays(1 - 180):yyyy-MM-dd}").And.Contain($"traffic|{first}|{_yesterday.AddDays(1 - 7):yyyy-MM-dd}");
        OpenPanel.Reads.Should().NotContain($"search|{second}|{_yesterday.AddDays(1 - 7):yyyy-MM-dd}", "a project without search data is asked for its whole history until it has some");
    }

    [Fact]
    public async Task Sites_ShouldBeCheckedChangedAndRemoved()
    {
        // Arrange
        var (org, app, _, first, second) = await SetupAsync();
        var viewer = await MemberAsync(org, OrgRole.Viewer);
        var other = await NewOrgAsync();
        var (otherApp, _) = await NewAppAsync(other, $"{Random.Shared.NextInt64(1000000000, 9999999999)}");
        var (_, site) = await SaveSiteAsync(org.Owner, org, first, "Mola site", app.AppId);
        await SyncAsync(org);

        // Act
        var (viewerHttp, _) = await SaveSiteAsync(viewer, org, second, "Studio");
        var (viewerRead, _) = await viewer.Client.GetAsync<MarketingOverviewDto>($"marketing/overview?organizationId={org.OrganizationId}");
        var (taken, _) = await SaveSiteAsync(org.Owner, org, first, "Again");
        var (unknownProject, _) = await SaveSiteAsync(org.Owner, org, "nothing", "Unknown");
        var (foreignApp, _) = await SaveSiteAsync(org.Owner, org, second, "Studio", otherApp.AppId);
        var (foreignSite, _) = await SaveSiteAsync(other.Owner, other, first, "Mine", siteId: site.Data.Id);
        var (foreignDetail, _) = await other.Owner.Client.GetAsync<MarketingProjectDetailDto>($"marketing/project?organizationId={other.OrganizationId}&siteId={site.Data.Id}");
        var (foreignAppDetail, _) = await other.Owner.Client.GetAsync<MarketingProjectDetailDto>($"marketing/project?organizationId={other.OrganizationId}&appId={app.AppId}");
        var (foreignRemove, _) = await other.Owner.Client.SendAsync<int>(HttpMethod.Delete, "marketing/site", new { organizationId = other.OrganizationId, siteId = site.Data.Id });
        var (badUrl, _) = await SaveSiteAsync(org.Owner, org, second, "Studio", url: "not an address");
        var (noName, _) = await SaveSiteAsync(org.Owner, org, second, " ");
        var reads = OpenPanel.Reads.Count(r => r.StartsWith("projects|", StringComparison.Ordinal));
        var (renamedHttp, renamed) = await SaveSiteAsync(org.Owner, org, first, "Mola web", app.AppId, site.Data.Id);
        var readsAfterRename = OpenPanel.Reads.Count(r => r.StartsWith("projects|", StringComparison.Ordinal));
        var (_, moved) = await SaveSiteAsync(org.Owner, org, $"{first}-new", "Mola web", app.AppId, site.Data.Id);
        await WaitForQueuedJobsAsync(org.OrganizationId, StoreJobKind.SyncMarketing);
        var movedRows = await _factory.DbAsync(db => db.SiteTrafficDays.CountAsync(d => d.SiteId == site.Data.Id));
        var (_, back) = await SaveSiteAsync(org.Owner, org, first, "Mola web", app.AppId, site.Data.Id);
        await WaitForQueuedJobsAsync(org.OrganizationId, StoreJobKind.SyncMarketing);
        var backRows = await _factory.DbAsync(db => db.SiteTrafficDays.CountAsync(d => d.SiteId == site.Data.Id));
        var (disconnect, _) = await org.Owner.Client.SendAsync<int>(HttpMethod.Delete, "marketing/openpanel/connection", new { organizationId = org.OrganizationId });
        var disconnected = await OverviewAsync(org);
        var (removeHttp, _) = await org.Owner.Client.SendAsync<int>(HttpMethod.Delete, "marketing/site", new { organizationId = org.OrganizationId, siteId = site.Data.Id });
        var left = await _factory.DbAsync(db => db.SiteTrafficDays.CountAsync(d => d.OrganizationId == org.OrganizationId));

        // Assert
        viewerHttp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        viewerRead.StatusCode.Should().Be(HttpStatusCode.OK);
        taken.StatusCode.Should().Be(HttpStatusCode.Conflict);
        unknownProject.StatusCode.Should().Be(HttpStatusCode.NotFound);
        foreignApp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        foreignSite.StatusCode.Should().Be(HttpStatusCode.NotFound);
        foreignDetail.StatusCode.Should().Be(HttpStatusCode.NotFound);
        foreignAppDetail.StatusCode.Should().Be(HttpStatusCode.NotFound);
        foreignRemove.StatusCode.Should().Be(HttpStatusCode.NotFound);
        badUrl.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        noName.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        renamedHttp.StatusCode.Should().Be(HttpStatusCode.OK, renamed.MessagesToString());
        renamed.Data.SyncedDate.Should().NotBeNull("a rename keeps the history");
        readsAfterRename.Should().Be(reads, "a rename does not ask OpenPanel");
        moved.Data.SyncedDate.Should().BeNull();
        movedRows.Should().Be(0, "the days of the project before belong to another site");
        back.Data.ProjectId.Should().Be(first);
        backRows.Should().Be(60);
        disconnect.StatusCode.Should().Be(HttpStatusCode.OK);
        disconnected.HasConnection.Should().BeFalse();
        disconnected.Totals.Visits.Value.Should().Be(70, "the days already read stay without a connection");
        removeHttp.StatusCode.Should().Be(HttpStatusCode.OK);
        left.Should().Be(0);
    }

    [Fact]
    public async Task Failures_ShouldBeNotedOnTheSite_WithoutLosingWhatWasRead()
    {
        // Arrange
        var (org, app, _, first, second) = await SetupAsync();
        await SaveSiteAsync(org.Owner, org, first, "Mola site", app.AppId);
        await SaveSiteAsync(org.Owner, org, second, "Studio");
        await SyncAsync(org);

        // Act
        OpenPanel.SearchFailures[first] = new StoreCallException("OpenPanel answered 500: search console", 500, true);
        OpenPanel.Failures[second] = new StoreCallException("OpenPanel answered 404: gone", 404, false);
        await SyncAsync(org);
        var partial = await OverviewAsync(org);
        var (_, partialSources) = await org.Owner.Client.GetAsync<MarketingSourcesDto>($"marketing/sources?organizationId={org.OrganizationId}");
        OpenPanel.Failures[first] = new StoreCallException("OpenPanel answered 401: revoked", 401, false);
        OpenPanel.Failures[second] = OpenPanel.Failures[first];
        await SyncAsync(org);
        var (_, revokedSources) = await org.Owner.Client.GetAsync<MarketingSourcesDto>($"marketing/sources?organizationId={org.OrganizationId}");
        var kept = await OverviewAsync(org);

        // Assert
        partial.Totals.Visits.Value.Should().Be(98);
        partial.Totals.SearchClicks.Value.Should().Be(10);
        partialSources.Data.Connection.Status.Should().Be(ConnectionStatus.Verified, "one site that answers proves the client");
        partialSources.Data.Sites.Single(s => s.ProjectId == first).SyncError.Should().Contain("Google Search").And.Contain("500");
        partialSources.Data.Sites.Single(s => s.ProjectId == second).SyncError.Should().Contain("404");
        revokedSources.Data.Connection.Status.Should().Be(ConnectionStatus.Rejected);
        kept.Totals.Visits.Value.Should().Be(98);
    }

    [Fact]
    public async Task Schedule_ShouldQueueOrganizationsWithAConnectionAndASite()
    {
        // Arrange
        var (org, _, _, first, _) = await SetupAsync();
        var (withoutSite, _, _, _, _) = await SetupAsync();
        await SaveSiteAsync(org.Owner, org, first, "Mola site");
        await WaitForQueuedJobsAsync(org.OrganizationId, StoreJobKind.SyncMarketing);

        // Act
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IMarketingService>().QueueScheduledAsync(TestContext.Current.CancellationToken);
        var jobs = await _factory.DbAsync(db => db.StoreJobs.AsNoTracking().Where(j => j.Kind == StoreJobKind.SyncMarketing).Select(j => j.OrganizationId).ToListAsync());

        // Assert
        jobs.Count(o => o == org.OrganizationId).Should().Be(2);
        jobs.Should().NotContain(withoutSite.OrganizationId);
        await WaitForQueuedJobsAsync(org.OrganizationId, StoreJobKind.SyncMarketing);
    }

    [Fact]
    public async Task FollowedProjects_ShouldAllBecomeSites_ExceptTheRemovedOnes()
    {
        // Arrange: one of the OpenPanel projects is named like the app.
        var (org, app, secret, first, second) = await SetupAsync();
        var appName = await _factory.DbAsync(db => db.Apps.Where(a => a.Id == app.AppId).Select(a => a.Name).SingleAsync());
        OpenPanel.Projects[secret] = [.. OpenPanel.Projects[secret], new OpenPanelProject($"{first}-app", appName, "kuzey", null)];

        // Act
        var (http, connection) = await org.Owner.Client.PutAsync<OpenPanelConnectionDto>("marketing/openpanel/connection", new { organizationId = org.OrganizationId, baseUrl = _address, clientId = "client-1", clientSecret = secret, followProjects = true });
        await WaitForQueuedJobsAsync(org.OrganizationId, StoreJobKind.SyncMarketing);
        var sites = await SitesAsync();
        var overview = await OverviewAsync(org);
        await org.Owner.Client.SendAsync<int>(HttpMethod.Delete, "marketing/site", new { organizationId = org.OrganizationId, siteId = sites.Single(s => s.ProjectId == second).Id });
        OpenPanel.Projects[secret] = [.. OpenPanel.Projects[secret], new OpenPanelProject($"{first}-later", "Later", "kuzey", "later.example")];
        await SyncAsync(org);
        var after = await SitesAsync();
        var (backHttp, back) = await SaveSiteAsync(org.Owner, org, second, "Studio again");
        await SyncAsync(org);
        var (_, kept) = await ConnectAsync(org.Owner, org, null);
        var ignored = await _factory.DbAsync(db => db.OpenPanelConnections.Where(c => c.OrganizationId == org.OrganizationId).Select(c => c.IgnoredProjectIds).SingleAsync());

        // Assert
        http.StatusCode.Should().Be(HttpStatusCode.OK, connection.MessagesToString());
        connection.Data.FollowProjects.Should().BeTrue();
        sites.Select(s => s.ProjectId).Should().BeEquivalentTo(first, second, $"{first}-new", $"{first}-app");
        sites.Single(s => s.ProjectId == first).Should().BeEquivalentTo(new { Name = "Mola", Url = "https://mola.example", AppId = (int?)null }, o => o.ExcludingMissingMembers());
        sites.Single(s => s.ProjectId == $"{first}-app").AppId.Should().Be(app.AppId, "a site named like an app goes with it");
        overview.Totals.Visits.Value.Should().Be(98, "the new sites are read right away");
        after.Select(s => s.ProjectId).Should().BeEquivalentTo([first, $"{first}-new", $"{first}-app", $"{first}-later"], "a site removed here does not come back, a new project does");
        backHttp.StatusCode.Should().Be(HttpStatusCode.OK, back.MessagesToString());
        kept.Data.FollowProjects.Should().BeTrue("a save without the choice keeps it");
        ignored.Should().BeEmpty();

        async Task<List<MarketingSiteDto>> SitesAsync() => (await org.Owner.Client.GetAsync<MarketingSourcesDto>($"marketing/sources?organizationId={org.OrganizationId}")).Body.Data.Sites;
    }

    [Fact]
    public async Task Projects_ShouldBringAppsAndSitesTogether_AndLeavePackagesOut()
    {
        // Arrange
        var (org, app, _, first, second) = await SetupAsync();
        var viewer = await MemberAsync(org, OrgRole.Viewer);
        var other = await NewOrgAsync();
        var (_, site) = await SaveSiteAsync(org.Owner, org, first, "Mola site");
        var (_, blog) = await SaveSiteAsync(org.Owner, org, second, "Mola blog");
        await SyncAsync(org);
        // A followed package and a project saved while packages could still be a part of one.
        var old = await _factory.DbAsync(async db =>
        {
            var newGroup = new PackageGroup { OrganizationId = org.OrganizationId, Name = "Mola SDK" };
            db.Add(newGroup);
            await db.SaveChangesAsync();
            var grouped = new TrackedPackage { OrganizationId = org.OrganizationId, Registry = PackageRegistry.NuGet, Name = $"Mola.Client.{TestApi.Unique()}", PackageGroupId = newGroup.Id, TotalDownloads = 500 };
            db.Add(grouped);
            await db.SaveChangesAsync();
            var project = new MarketingProject { OrganizationId = org.OrganizationId, Name = "Mola", Parts = [new() { Kind = (MarketingPartKind)3, Id = newGroup.Id }, new() { Kind = MarketingPartKind.App, Id = app.AppId }] };
            db.Add(project);
            await db.SaveChangesAsync();

            return project.Id;
        });

        // Act
        var before = await OverviewAsync(org);
        var (savedHttp, saved) = await SaveAsync(org.Owner, org, "Mola", [(MarketingPartKind.App, app.AppId), (MarketingPartKind.Site, site.Data.Id)], old);
        var (packagePart, _) = await SaveAsync(org.Owner, org, "Old kind", [((MarketingPartKind)3, 1)]);
        var together = await OverviewAsync(org);
        var (_, parts) = await org.Owner.Client.GetAsync<MarketingProjectsDto>($"marketing/projects?organizationId={org.OrganizationId}");
        var (_, detail) = await org.Owner.Client.GetAsync<MarketingProjectDetailDto>($"marketing/project?organizationId={org.OrganizationId}&appId={app.AppId}&days=7");
        var (sameName, _) = await SaveAsync(org.Owner, org, "mola", [(MarketingPartKind.Site, blog.Data.Id)]);
        var (noParts, _) = await SaveAsync(org.Owner, org, "Nothing", []);
        var (viewerHttp, _) = await SaveAsync(viewer, org, "Mine", [(MarketingPartKind.Site, blog.Data.Id)]);
        var (foreignPart, _) = await SaveAsync(other.Owner, other, "Mine", [(MarketingPartKind.Site, site.Data.Id)]);
        var (foreignProject, _) = await SaveAsync(other.Owner, other, "Mine", [(MarketingPartKind.Site, site.Data.Id)], saved.Data.Id);
        var (foreignRead, _) = await other.Owner.Client.GetAsync<MarketingProjectDetailDto>($"marketing/project?organizationId={other.OrganizationId}&projectId={saved.Data.Id}");
        var (foreignRemove, _) = await other.Owner.Client.SendAsync<int>(HttpMethod.Delete, "marketing/project", new { organizationId = other.OrganizationId, projectId = saved.Data.Id });
        var (movedHttp, moved) = await SaveAsync(org.Owner, org, "Web", [(MarketingPartKind.Site, site.Data.Id), (MarketingPartKind.Site, blog.Data.Id)]);
        var apart = await OverviewAsync(org);
        var (renamedHttp, renamed) = await SaveAsync(org.Owner, org, "Webs", [(MarketingPartKind.Site, blog.Data.Id)], moved.Data.Id);
        var (removeHttp, _) = await org.Owner.Client.SendAsync<int>(HttpMethod.Delete, "marketing/project", new { organizationId = org.OrganizationId, projectId = saved.Data.Id });
        var last = await OverviewAsync(org);

        // Assert
        before.Projects.Select(p => p.Name).Should().Equal(["Mola", "Mola blog", "Mola site"], "packages are no part of marketing");
        packagePart.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        savedHttp.StatusCode.Should().Be(HttpStatusCode.OK, saved.MessagesToString());
        together.Projects.Select(p => p.Name).Should().Equal("Mola", "Mola blog");
        together.Projects[0].Figures.Visits.Value.Should().Be(70);
        together.Totals.Should().BeEquivalentTo(before.Totals, "putting parts together changes no total");
        parts.Data.Projects.Should().ContainSingle(p => p.Name == "Mola");
        parts.Data.Parts.Should().HaveCount(3);
        parts.Data.Parts.Single(p => p.Kind == MarketingPartKind.Site && p.Id == blog.Data.Id).ProjectId.Should().BeNull();
        parts.Data.Parts.Single(p => p.Kind == MarketingPartKind.App).ProjectId.Should().Be(saved.Data.Id);
        detail.Data.Project.ProjectId.Should().Be(saved.Data.Id);
        detail.Data.Sites.Should().ContainSingle();
        sameName.StatusCode.Should().Be(HttpStatusCode.Conflict);
        noParts.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        viewerHttp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        foreignPart.StatusCode.Should().Be(HttpStatusCode.NotFound);
        foreignProject.StatusCode.Should().Be(HttpStatusCode.NotFound);
        foreignRead.StatusCode.Should().Be(HttpStatusCode.NotFound);
        foreignRemove.StatusCode.Should().Be(HttpStatusCode.NotFound);
        movedHttp.StatusCode.Should().Be(HttpStatusCode.OK, moved.MessagesToString());
        apart.Projects.Single(p => p.Name == "Mola").Sites.Should().BeEmpty("the site left the project it was in");
        apart.Projects.Single(p => p.Name == "Web").Figures.Visits.Value.Should().Be(98);
        renamedHttp.StatusCode.Should().Be(HttpStatusCode.OK, renamed.MessagesToString());
        removeHttp.StatusCode.Should().Be(HttpStatusCode.OK);
        last.Projects.Select(p => p.Name).Should().BeEquivalentTo("Webs", "Pusula", "Mola site");
        last.Totals.Should().BeEquivalentTo(before.Totals);

        static Task<(HttpResponseMessage Http, Response<MarketingProjectNameDto> Body)> SaveAsync(TestUser user, Org org, string name, (MarketingPartKind Kind, int Id)[] parts, int? projectId = null)
            => user.Client.PutAsync<MarketingProjectNameDto>("marketing/project", new { organizationId = org.OrganizationId, projectId, name, parts = parts.Select(p => new { kind = p.Kind, id = p.Id }) });
    }

    [Fact]
    public async Task Mcp_ShouldReadAndManageTheSites_WithoutTheSecret()
    {
        // Arrange
        var (org, app, secret, first, second) = await SetupAsync();
        var ct = TestContext.Current.CancellationToken;
        var http = _factory.CreateClient();
        await using var mcp = await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress, "/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {await PatAsync(org.Owner, org.OrganizationId, readOnly: false)}" },
        }, http, NullLoggerFactory.Instance, ownsHttpClient: true), cancellationToken: ct);

        // Act
        var projects = await mcp.CallToolAsync("marketing_openpanel_projects_list", new Dictionary<string, object>(), cancellationToken: ct);
        var saved = await mcp.CallToolAsync("marketing_site_save", new Dictionary<string, object> { ["name"] = "Mola site", ["projectId"] = first, ["appId"] = app.AppId }, cancellationToken: ct);
        await WaitForQueuedJobsAsync(org.OrganizationId, StoreJobKind.SyncMarketing);
        var sync = await mcp.CallToolAsync("marketing_sync", new Dictionary<string, object>(), cancellationToken: ct);
        await WaitForQueuedJobsAsync(org.OrganizationId, StoreJobKind.SyncMarketing);
        var overview = await mcp.CallToolAsync("marketing_get", new Dictionary<string, object> { ["days"] = 7 }, cancellationToken: ct);
        var project = await mcp.CallToolAsync("marketing_project_get", new Dictionary<string, object> { ["appId"] = app.AppId, ["days"] = 7 }, cancellationToken: ct);
        var sources = await mcp.CallToolAsync("marketing_sources_get", new Dictionary<string, object>(), cancellationToken: ct);
        var siteId = JsonDocument.Parse(Text(saved)).RootElement.GetProperty("data").GetProperty("id").GetInt32();
        var parts = await mcp.CallToolAsync("marketing_projects_list", new Dictionary<string, object>(), cancellationToken: ct);
        var together = await mcp.CallToolAsync("marketing_project_save", new Dictionary<string, object> { ["name"] = "Mola", ["parts"] = new[] { new Dictionary<string, object> { ["kind"] = 1, ["id"] = app.AppId } } }, cancellationToken: ct);
        var projectId = JsonDocument.Parse(Text(together)).RootElement.GetProperty("data").GetProperty("id").GetInt32();
        var projectDetail = await mcp.CallToolAsync("marketing_project_get", new Dictionary<string, object> { ["projectId"] = projectId, ["days"] = 7 }, cancellationToken: ct);
        var projectRemoved = await mcp.CallToolAsync("marketing_project_remove", new Dictionary<string, object> { ["projectId"] = projectId }, cancellationToken: ct);
        var removed = await mcp.CallToolAsync("marketing_site_remove", new Dictionary<string, object> { ["siteId"] = siteId }, cancellationToken: ct);
        var tools = await mcp.ListToolsAsync(cancellationToken: ct);

        // Assert
        foreach (var result in new[] { projects, saved, sync, overview, project, sources, parts, together, projectDetail, projectRemoved, removed })
            result.IsError.Should().NotBe(true, Text(result));

        Text(projects).Should().Contain(second);
        JsonDocument.Parse(Text(overview)).RootElement.GetProperty("data").GetProperty("totals").GetProperty("visits").GetProperty("value").GetDecimal().Should().Be(70);
        Text(project).Should().Contain("mola app");
        Text(sources).Should().NotContain(secret);
        tools.Should().NotContain(t => t.Name.Contains("openpanel_connection", StringComparison.Ordinal), "the client secret never passes through MCP");
        (await _factory.DbAsync(db => db.Set<MarketingSite>().AnyAsync(s => s.OrganizationId == org.OrganizationId))).Should().BeFalse();
    }
}
