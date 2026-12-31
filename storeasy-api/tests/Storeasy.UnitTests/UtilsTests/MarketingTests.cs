using FluentAssertions;
using Storeasy.Application.Dtos.MarketingDtos;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Utils.Marketing;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Registries;
using System.Text.Json;

namespace Storeasy.UnitTests.UtilsTests;

[Trait("Utils Unit Tests", "Marketing: OpenPanel answers, addresses, how far back a read goes, and the side by side figures.")]
public class MarketingTests
{
    private static readonly DateOnly _to = new(2026, 11, 30);
    private static readonly DateOnly _from = _to.AddDays(-6);

    private static SiteTrafficDay Day(int siteId, int daysAgo, long visits, long? clicks = null, long? impressions = null, double? position = null) => new()
    {
        SiteId = siteId,
        Date = _to.AddDays(-daysAgo),
        Visits = visits,
        PageViews = visits * 2,
        BounceRate = 0.5,
        VisitSeconds = 30,
        SearchClicks = clicks,
        SearchImpressions = impressions,
        SearchPosition = position,
    };

    private static MarketingRows Rows(List<MarketingSite> sites, List<SiteTrafficDay> traffic, List<StoreMetric> metrics = null, bool hasRevenue = false, RevenueReportDto revenue = null, List<App> apps = null) => new()
    {
        From = _from,
        To = _to,
        PreviousFrom = _from.AddDays(-7),
        PreviousTo = _from.AddDays(-1),
        Revenue = revenue ?? new RevenueReportDto { Currency = "USD" },
        HasRevenueSource = hasRevenue,
        Apps = apps ?? [],
        Sites = sites,
        Traffic = traffic,
        Metrics = metrics ?? [],
    };

    /// <summary>Downloads of a package: <paramref name="perDay"/> on each of <paramref name="days"/> days, the last one <paramref name="late"/> days before the period's end.</summary>
    private static IEnumerable<PackageDay> Downloads(int packageId, long perDay, int days = 14, int late = 0)
        => Enumerable.Range(late, days - late).Select(i => new PackageDay(packageId, _to.AddDays(-i), perDay));

    private static MarketingSiteDto Dto(MarketingSite site) => new() { Id = site.Id, Name = site.Name };

    [Theory]
    [InlineData("https://stats.example.com/api/", "https://stats.example.com/api")]
    [InlineData(" https://api.openpanel.dev ", "https://api.openpanel.dev")]
    [InlineData("https://stats.example.com/api?x=1", "https://stats.example.com/api")]
    [InlineData("https://user:pass@stats.example.com", null)]
    [InlineData("stats.example.com", null)]
    [InlineData("ftp://stats.example.com", null)]
    [InlineData(null, null)]
    public void BaseUrl_ShouldBeStoredWithoutItsEnd(string value, string expected) => OpenPanelRules.NormalizeBaseUrl(value).Should().Be(expected);

    [Theory]
    [InlineData("mola.example", "https://mola.example")]
    [InlineData("http://mola.example/tr/", "http://mola.example/tr")]
    [InlineData("  ", "")]
    [InlineData("not an address", null)]
    [InlineData("javascript://mola.example", null)]
    public void SiteUrl_ShouldBeAnAddressOrNothing(string value, string expected) => OpenPanelRules.NormalizeSiteUrl(value).Should().Be(expected);

    [Theory]
    [InlineData("https://stats.example.com/api", "https://stats.example.com/kuzey/mola")]
    [InlineData("https://api.openpanel.dev", "https://dashboard.openpanel.dev/kuzey/mola")]
    [InlineData("https://stats.example.com", null)]
    [InlineData(null, null)]
    public void DashboardUrl_ShouldPointToTheProject(string baseUrl, string expected) => OpenPanelRules.DashboardUrl(baseUrl, "kuzey", "mola").Should().Be(expected);

    [Fact]
    public void ReadFrom_ShouldStartWithTheBackfill_ThenRepeatTheLastWeek()
    {
        OpenPanelRules.ReadFrom(_to, null, 180).Should().Be(_to.AddDays(-180));
        OpenPanelRules.ReadFrom(_to, _to.AddDays(-1), 180).Should().Be(_to.AddDays(-8));
        OpenPanelRules.ReadFrom(_to, _to.AddDays(-400), 180).Should().Be(_to.AddDays(-180));
    }

    [Fact]
    public void Answers_ShouldBeReadWithNumbersAsTextAndDaysAsInstants()
    {
        // Act
        var traffic = OpenPanelResponses.Traffic("""{"metrics":{},"series":[{"date":"2026-11-29T21:00:00.000Z","total_sessions":"12","total_screen_views":30,"bounce_rate":45.5,"avg_session_duration":61.2},{"total_sessions":5}]}""");
        var search = OpenPanelResponses.Search("""{"data":[{"date":"2026-11-28","clicks":3,"impressions":"40","ctr":0.075,"position":4.2}]}""");
        var referrers = OpenPanelResponses.Referrers("""[{"name":"","sessions":2},{"name":"Google","sessions":9},{"name":"Bing","sessions":0}]""", 10);
        var queries = OpenPanelResponses.SearchRows("""[{"query":"a","clicks":1,"impressions":5,"position":3.14},{"query":"b","clicks":4,"impressions":9,"position":1},{"query":"c","clicks":1,"impressions":50,"position":8}]""", "query", 2);
        var broken = () => OpenPanelResponses.Traffic("""{"message":"hello"}""");

        // Assert
        traffic.Should().Equal(new OpenPanelTrafficDay(new DateOnly(2026, 11, 30), 12, 30, 0.455, 61.2));
        search.Should().Equal(new OpenPanelSearchDay(new DateOnly(2026, 11, 28), 3, 40, 4.2));
        referrers.Select(r => (r.Name, r.Count)).Should().Equal(("Google", 9L), (null, 2L));
        queries.Select(q => q.Name).Should().Equal("b", "c");
        broken.Should().Throw<JsonException>();
    }

    [Fact]
    public void Search_ShouldEndAtItsLatestDay_AndCompareAsManyDays()
    {
        // Arrange: 14 days of search data without the last two.
        var site = new MarketingSite { Id = 1, Name = "Mola", SearchLatestDate = _to.AddDays(-2) };
        var traffic = Enumerable.Range(0, 14).Select(i => i < 2 ? Day(1, i, 10) : Day(1, i, 10, 1, 10, i < 7 ? 2 : 6)).ToList();

        // Act
        var overview = MarketingFigures.Overview(Rows([site], traffic), Dto);

        // Assert
        overview.SearchThrough.Should().Be(_to.AddDays(-2));
        overview.Totals.Visits.Should().BeEquivalentTo(new { Value = 70m, Previous = 70m });
        overview.Totals.SearchClicks.Should().BeEquivalentTo(new { Value = 5m, Previous = 5m });
        overview.Totals.SearchPosition.Should().BeEquivalentTo(new { Value = 2m, Previous = 6m, Change = (double?)null }, o => o.ExcludingMissingMembers());
        overview.Daily.Select(d => d.SearchClicks).Should().Equal(1, 1, 1, 1, 1, null, null);
    }

    [Fact]
    public void Position_ShouldBeWeightedByImpressions()
    {
        var site = new MarketingSite { Id = 1, Name = "Mola", SearchLatestDate = _to };

        MarketingFigures.Overview(Rows([site], [Day(1, 0, 1, 1, 90, 2), Day(1, 1, 1, 1, 10, 12)]), Dto).Totals.SearchPosition.Value.Should().Be(3m);
    }

    [Fact]
    public void Projects_ShouldBeAppsThenSitesWithoutOne_AndNullWithoutASource()
    {
        // Arrange
        var sites = new List<MarketingSite>
        {
            new() { Id = 1, AppId = 7, Name = "Mola web" },
            new() { Id = 2, AppId = 7, Name = "Mola blog" },
            new() { Id = 3, Name = "Studio" },
            new() { Id = 4, Name = "Agency" },
        };
        var metrics = new List<StoreMetric> { new() { Date = _to, Downloads = 20, PageViews = 100, StoreApp = new StoreApp { AppId = 7 } } };
        var rows = Rows(sites, [Day(1, 0, 5), Day(2, 0, 3), Day(3, 0, 2)], metrics, apps: [new App { Id = 9, Name = "Other" }, new App { Id = 7, Name = "Mola" }]);

        // Act
        var overview = MarketingFigures.Overview(rows, Dto);
        var detail = MarketingFigures.Detail(rows, new MarketingKey(MarketingPartKind.App, 7), Dto);

        // Assert
        overview.Projects.Select(p => p.Name).Should().Equal("Other", "Mola", "Agency", "Studio");
        overview.Projects[0].Figures.Visits.Value.Should().BeNull("an app without a site has no visits to show, not zero");
        overview.Projects[1].Figures.Visits.Value.Should().Be(8);
        overview.Projects[1].Figures.Downloads.Value.Should().Be(20);
        overview.Projects[1].Figures.Revenue.Value.Should().BeNull("no store connection delivers sales reports");
        overview.Projects[1].Figures.SearchClicks.Value.Should().BeNull("Search Console is not connected");
        overview.Totals.Visits.Value.Should().Be(10);
        detail.Sites.Select(s => s.Site.Name).Should().Equal("Mola blog", "Mola web");
        detail.Sites[1].Figures.Visits.Value.Should().Be(5);
        detail.Sites[1].Engagement.Should().BeEquivalentTo(new { PagesPerVisit = 2d, BounceRate = 0.5, VisitSeconds = 30d });
        detail.Daily.Should().HaveCount(7);
    }

    [Fact]
    public void Revenue_ShouldBeZeroForAnAppWithoutSales_WhenAStoreDeliversReports()
    {
        // Arrange
        var revenue = new RevenueReportDto { Currency = "USD", Proceeds = 12.5m, ByApp = [new RevenueSliceDto { Key = "7", Proceeds = 12.5m }] };

        // Act
        var overview = MarketingFigures.Overview(Rows([], [], null, true, revenue, [new App { Id = 7, Name = "Mola" }, new App { Id = 9, Name = "Other" }]), Dto);

        // Assert
        overview.Totals.Revenue.Value.Should().Be(12.5m);
        overview.Projects.Select(p => p.Figures.Revenue.Value).Should().Equal(12.5m, 0m);
        overview.Projects[0].Figures.Revenue.Previous.Should().BeNull();
    }

    /// <summary>
    /// Two apps (the second hidden), a site of each and one of its own, a package group of two, a package of the first app and
    /// one without anything.
    /// </summary>
    private static MarketingRows Everything(params MarketingProject[] projects) => Rows(
        [new() { Id = 1, AppId = 7, Name = "Mola web" }, new() { Id = 2, AppId = 8, Name = "Old web" }, new() { Id = 3, Name = "Sail", Url = "https://sail.example" }],
        [Day(1, 0, 5), Day(2, 0, 50), Day(3, 0, 2)],
        [new() { Date = _to, Downloads = 20, StoreApp = new StoreApp { AppId = 7 } }],
        hasRevenue: true,
        new RevenueReportDto { Currency = "USD", Proceeds = 9, ByApp = [new RevenueSliceDto { Key = "7", Proceeds = 9 }], PreviousByApp = [new RevenueSliceDto { Key = "7", Proceeds = 4 }] },
        [new App { Id = 7, Name = "Mola", IconUrl = "https://cdn.example/mola.png" }, new App { Id = 8, Name = "Old", HiddenDate = DateTime.UtcNow }]) with
    {
        Projects = projects,
        PackageGroups = [new() { Id = 4, Name = "Sail SDK" }, new() { Id = 5, Name = "Empty" }],
        Packages =
        [
            new() { Id = 11, Name = "sail-core", Registry = PackageRegistry.Npm, PackageGroupId = 4, TotalDownloads = 900 },
            new() { Id = 12, Name = "Sail.Client", Registry = PackageRegistry.NuGet, PackageGroupId = 4 },
            new() { Id = 13, Name = "mola-tools", Registry = PackageRegistry.Npm, AppId = 7 },
            new() { Id = 14, Name = "alone", Registry = PackageRegistry.PyPI },
        ],
        PackageDays = [.. Downloads(11, 10), .. Downloads(12, 1), .. Downloads(13, 3)],
    };

    private static MarketingProject Project(int id, string name, params (MarketingPartKind Kind, int Id)[] parts)
        => new() { Id = id, Name = name, Parts = [.. parts.Select(p => new MarketingPart { Kind = p.Kind, Id = p.Id })] };

    [Fact]
    public void Everything_ShouldHaveARow_WithoutAnyProject()
    {
        // Act
        var overview = MarketingFigures.Overview(Everything(), Dto);

        // Assert
        overview.Projects.Select(p => p.Name).Should().Equal("Mola", "Sail", "Sail SDK", "alone");
        overview.Projects.Select(p => (p.ProjectId, p.AppId, p.SiteId, p.PackageGroupId, p.PackageId)).Should().Equal((null, 7, null, null, null), (null, null, 3, null, null), (null, null, null, 4, null), (null, null, null, null, 14));
        overview.Projects[0].Packages.Select(p => p.Name).Should().Equal(["mola-tools"], "a package of an app goes with it");
        overview.Projects[0].Figures.PackageDownloads.Value.Should().Be(21);
        overview.Projects[0].Figures.Downloads.Value.Should().Be(20, "store and package downloads are not mixed");
        overview.Projects[1].Figures.PackageDownloads.Value.Should().BeNull();
        overview.Projects[1].Figures.Revenue.Value.Should().BeNull("a site sells nothing in a store");
        overview.Projects[2].Figures.PackageDownloads.Should().BeEquivalentTo(new { Value = 77m, Previous = 77m }, o => o.ExcludingMissingMembers());
        overview.Projects[3].Figures.PackageDownloads.Value.Should().BeNull("the registry gave no day yet");
        overview.Totals.Visits.Value.Should().Be(57, "the totals keep the hidden app");
        overview.Totals.PackageDownloads.Value.Should().Be(98);
        overview.Daily[^1].PackageDownloads.Should().Be(14);
    }

    [Fact]
    public void Project_ShouldBringItsPartsTogether_AndTheRestStays()
    {
        // Arrange: the second project comes too late for the site, and the first one has a part that was deleted.
        var rows = Everything(Project(1, "Sail", (MarketingPartKind.Site, 3), (MarketingPartKind.PackageGroup, 4), (MarketingPartKind.App, 7), (MarketingPartKind.Site, 99)), Project(2, "Late", (MarketingPartKind.Site, 3)));

        // Act
        var overview = MarketingFigures.Overview(rows, Dto);
        var bySite = MarketingFigures.Detail(rows, new MarketingKey(MarketingPartKind.Site, 1), Dto);
        var byPackage = MarketingFigures.Detail(rows, new MarketingKey(MarketingPartKind.Package, 11), Dto);
        var parts = MarketingFigures.Parts(rows);

        // Assert
        overview.Projects.Select(p => p.Name).Should().Equal("Late", "Sail", "alone");
        overview.Projects[0].Figures.Visits.Value.Should().BeNull();
        overview.Projects[1].ProjectId.Should().Be(1);
        overview.Projects[1].IconUrl.Should().Be("https://cdn.example/mola.png");
        overview.Projects[1].Apps.Should().ContainSingle(a => a.Id == 7);
        overview.Projects[1].Sites.Select(s => s.Name).Should().Equal(["Mola web", "Sail"], "the app brought its site");
        overview.Projects[1].Figures.Visits.Value.Should().Be(7);
        overview.Projects[1].Figures.PackageDownloads.Value.Should().Be(98);
        overview.Projects[1].Figures.Revenue.Should().BeEquivalentTo(new { Value = 9m, Previous = 4m }, o => o.ExcludingMissingMembers());
        bySite.Project.ProjectId.Should().Be(1, "a part opens its project");
        byPackage.Packages.Select(p => (p.Package.Name, p.Downloads.Value, p.TotalDownloads)).Should().Equal(("sail-core", 70m, 900L), ("mola-tools", 21m, null), ("Sail.Client", 7m, null));
        byPackage.Daily[^1].Revenue.Should().Be(0);
        parts.Select(p => (p.Kind, p.Id, p.ProjectId)).Should().Equal((MarketingPartKind.App, 7, 1), (MarketingPartKind.Site, 3, 1), (MarketingPartKind.PackageGroup, 4, 1), (MarketingPartKind.Package, 14, null));
    }

    [Fact]
    public void Detail_ShouldOpenAHiddenApp_AndFindNothingUnknown()
    {
        MarketingFigures.Detail(Everything(), new MarketingKey(MarketingPartKind.App, 8), Dto).Project.Figures.Visits.Value.Should().Be(50);

        foreach (var kind in new MarketingPartKind?[] { null, MarketingPartKind.App, MarketingPartKind.Site, MarketingPartKind.PackageGroup, MarketingPartKind.Package })
            MarketingFigures.Detail(Everything(), new MarketingKey(kind, 404), Dto).Should().BeNull();
    }

    [Fact]
    public void PackageDownloads_ShouldCompareAsManyDays_AndOnlyWholePeriods()
    {
        // Arrange: the registry is two days behind; the other package is followed for five days only.
        var behind = Everything() with { PackageDays = [.. Downloads(11, 10, late: 2)] };
        var fresh = Everything() with { PackageDays = [.. Downloads(11, 10), .. Downloads(12, 1, days: 5)] };

        // Act
        var late = MarketingFigures.Overview(behind, Dto).Totals.PackageDownloads;
        var young = MarketingFigures.Overview(fresh, Dto).Totals.PackageDownloads;

        // Assert
        late.Should().BeEquivalentTo(new { Value = 50m, Previous = 50m }, o => o.ExcludingMissingMembers());
        young.Value.Should().Be(75);
        young.Previous.Should().BeNull("a package just followed would look like growth");
    }
}
