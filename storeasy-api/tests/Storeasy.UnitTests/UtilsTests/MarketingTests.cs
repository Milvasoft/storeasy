using FluentAssertions;
using Storeasy.Application.Dtos.MarketingDtos;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Utils.Marketing;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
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

    private static MarketingRows Rows(List<MarketingSite> sites, List<SiteTrafficDay> traffic, List<StoreMetric> metrics = null, bool hasRevenue = false, RevenueReportDto revenue = null)
        => new(_from, _to, _from.AddDays(-7), _from.AddDays(-1), revenue ?? new RevenueReportDto { Currency = "USD" }, hasRevenue, sites, traffic, metrics ?? []);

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
        var overview = MarketingFigures.Overview(Rows([site], traffic), [], Dto);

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

        MarketingFigures.Overview(Rows([site], [Day(1, 0, 1, 1, 90, 2), Day(1, 1, 1, 1, 10, 12)]), [], Dto).Totals.SearchPosition.Value.Should().Be(3m);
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
        var rows = Rows(sites, [Day(1, 0, 5), Day(2, 0, 3), Day(3, 0, 2)], metrics);

        // Act
        var overview = MarketingFigures.Overview(rows, [new App { Id = 9, Name = "Other" }, new App { Id = 7, Name = "Mola" }], Dto);
        var detail = MarketingFigures.AppDetail(rows, new App { Id = 7, Name = "Mola" }, Dto);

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
        var overview = MarketingFigures.Overview(Rows([], [], null, true, revenue), [new App { Id = 7, Name = "Mola" }, new App { Id = 9, Name = "Other" }], Dto);

        // Assert
        overview.Totals.Revenue.Value.Should().Be(12.5m);
        overview.Projects.Select(p => p.Figures.Revenue.Value).Should().Equal(12.5m, 0m);
        overview.Projects[0].Figures.Revenue.Previous.Should().BeNull();
    }
}
