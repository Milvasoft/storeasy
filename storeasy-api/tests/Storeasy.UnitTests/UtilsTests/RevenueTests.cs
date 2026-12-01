using FluentAssertions;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Content;
using Storeasy.Domain.Eas;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Events;
using Storeasy.Domain.Feedback;
using Storeasy.Domain.Registries;
using Storeasy.Domain.Stores;
using System.IO.Compression;
using System.Text;

namespace Storeasy.UnitTests.UtilsTests;

[Trait("Utils Unit Tests", "Revenue: App Store and Google Play sales reports, ECB rates and conversions, RevenueCat answers, periods, the revenue report and the dashboard figures.")]
public class RevenueTests
{
    private const string _appleHeader = "Provider\tProvider Country\tSKU\tDeveloper\tTitle\tVersion\tProduct Type Identifier\tUnits\tDeveloper Proceeds\tBegin Date\tEnd Date\tCustomer Currency\tCountry Code\tCurrency of Proceeds\tApple Identifier\tCustomer Price\tPromo Code\tParent Identifier\tSubscription\tPeriod\tCategory\tCMB\tDevice\tSupported Platforms\tProceeds Reason\tPreserved Pricing\tClient\tOrder Type";

    public static string AppleReport(params string[] lines) => string.Join('\n', [_appleHeader, .. lines]) + "\n";

    public static string AppleLine(string sku, string type, int units, string proceeds, string date, string customerCurrency, string country, string proceedsCurrency, string appleId, string price, string parent = "")
        => $"APPLE\tUS\t{sku}\tKuzey\tTitle\t1.0\t{type}\t{units}\t{proceeds}\t{date}\t{date}\t{customerCurrency}\t{country}\t{proceedsCurrency}\t{appleId}\t{price}\t\t{parent}\t\t\tUtilities\t\tiPhone\tiOS\t\t\t\t";

    public static byte[] Zip(string name, string text)
    {
        using var stream = new MemoryStream();

        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(archive.CreateEntry(name).Open(), Encoding.UTF8);

            writer.Write(text);
        }

        return stream.ToArray();
    }

    [Theory]
    [InlineData("1", RevenueProductType.App)]
    [InlineData("1F", RevenueProductType.App)]
    [InlineData("F1", RevenueProductType.App)]
    [InlineData("IA1", RevenueProductType.InApp)]
    [InlineData("IAY", RevenueProductType.Subscription)]
    [InlineData("IA9-M", RevenueProductType.Subscription)]
    [InlineData("7", null)]
    [InlineData("3F", null)]
    [InlineData("IA3", null)]
    public void AppleProductType_ShouldFollowApplesIdentifiers(string identifier, RevenueProductType? type)
        => SalesReports.AppleProductType(identifier).Should().Be(type);

    [Fact]
    public void Apple_ShouldReadUnitsProceedsAndCurrencies_AndSkipUpdates()
    {
        var report = AppleReport(AppleLine("MOLA", "1F", 3, "2.10", "11/30/2026", "EUR", "DE", "EUR", "1234567890", "2.99"),
                                 AppleLine("MOLA", "7", 50, "0", "11/30/2026", "USD", "US", "USD", "1234567890", "0"),
                                 AppleLine("mola.pro.monthly", "IAY", 2, "3.50", "11/30/2026", "TRY", "TR", "TRY", "6600000001", "149.99", "MOLA"),
                                 AppleLine("MOLA", "1F", -1, "2.10", "11/30/2026", "EUR", "DE", "EUR", "1234567890", "-2.99"));

        var lines = SalesReports.Combine(SalesReports.ParseAppleSummary(report));

        lines.Should().HaveCount(2);
        var app = lines.Single(l => l.ProductType == RevenueProductType.App);
        app.Should().BeEquivalentTo(new { Date = new DateOnly(2026, 11, 30), Country = "DE", AppExternalId = "1234567890", Units = 2L, ProceedsCurrency = "EUR" }, o => o.ExcludingMissingMembers());
        app.ProceedsAmount.Should().Be(2 * 2.10m);
        app.CustomerAmount.Should().Be(3 * 2.99m - 2.99m);
        var subscription = lines.Single(l => l.ProductType == RevenueProductType.Subscription);
        subscription.AppExternalId.Should().BeNull("an in-app purchase names its app by the parent SKU");
        subscription.ParentSku.Should().Be("MOLA");
        subscription.ProceedsAmount.Should().Be(7.00m);
    }

    [Fact]
    public void Apple_ShouldFailLoudly_WhenAColumnIsMissing()
    {
        var act = () => SalesReports.ParseAppleSummary("SKU\tUnits\nA\t1\n");

        act.Should().Throw<FormatException>().WithMessage("*Begin Date*");
    }

    [Fact]
    public void PlaySales_ShouldEstimateProceeds_AndCountRefunds()
    {
        const string csv = "Order Number,Order Charged Date,Order Charged Timestamp,Financial Status,Device Model,Product Title,Package ID,Product Type,SKU ID,Currency of Sale,Item Price,Taxes Collected,Charged Amount,City of Buyer,State of Buyer,Postcode of Buyer,Country of Buyer\n"
                           + "GPA.1,2026-11-02,1793000000,Charged,Pixel,Pro,com.kuzey.mola,subscription,pro_monthly,TRY,100.00,18.00,118.00,,,,TR\n"
                           + "GPA.2,2026-11-02,1793000000,Charged,Pixel,Pro,com.kuzey.mola,subscription,pro_monthly,TRY,100.00,18.00,118.00,,,,TR\n"
                           + "GPA.1,2026-11-02,1793000000,Refund,Pixel,Pro,com.kuzey.mola,subscription,pro_monthly,TRY,100.00,18.00,118.00,,,,TR\n";

        var lines = SalesReports.Combine(SalesReports.ParsePlaySales(SalesReports.ReadZip(Zip("salesreport_202611.csv", csv)), 0.15m));

        var line = lines.Should().ContainSingle().Subject;
        line.Should().BeEquivalentTo(new { AppExternalId = "com.kuzey.mola", ProductType = RevenueProductType.Subscription, Units = 1L, CustomerAmount = 100.00m, ProceedsAmount = 85.00m, Estimated = true, Country = "TR" }, o => o.ExcludingMissingMembers());
    }

    [Fact]
    public void PlayEarnings_ShouldAddEveryLineOfAnOrder()
    {
        const string csv = "Description,Transaction Date,Transaction Time,Tax Type,Transaction Type,Refund Type,Product Title,Package ID,Product Type,SKU ID,Hardware,Buyer Country,Buyer State,Buyer Postcode,Buyer Currency,Amount (Buyer Currency),Currency Conversion Rate,Merchant Currency,Amount (Merchant Currency)\n"
                           + "GPA.1,\"Nov 2, 2026\",10:00:00 AM PST,,Charge,,Pro,com.kuzey.mola,subscription,pro_monthly,Pixel,TR,,,TRY,100.00,0.029,USD,2.90\n"
                           + "GPA.1,\"Nov 2, 2026\",10:00:00 AM PST,,Google fee,,Pro,com.kuzey.mola,subscription,pro_monthly,Pixel,TR,,,TRY,-15.00,0.029,USD,-0.44\n";

        var line = SalesReports.Combine(SalesReports.ParsePlayEarnings(csv)).Should().ContainSingle().Subject;

        line.Should().BeEquivalentTo(new { Date = new DateOnly(2026, 11, 2), Units = 1L, CustomerAmount = 100.00m, ProceedsCurrency = "USD", ProceedsAmount = 2.46m, Estimated = false }, o => o.ExcludingMissingMembers());
    }

    [Fact]
    public void Rates_ShouldParseTheEcbXml_AndConvertThroughTheEuro()
    {
        const string xml = """
            <?xml version="1.0" encoding="UTF-8"?><gesmes:Envelope xmlns:gesmes="http://www.gesmes.org/xml/2002-08-01" xmlns="http://www.ecb.int/vocabulary/2002-08-01/eurofxref"><Cube>
            <Cube time="2026-11-27"><Cube currency="USD" rate="1.10"/><Cube currency="TRY" rate="55.00"/></Cube>
            <Cube time="2026-11-30"><Cube currency="USD" rate="1.0894"/><Cube currency="TRY" rate="55.3554"/></Cube>
            </Cube></gesmes:Envelope>
            """;

        var parsed = ExchangeRates.Parse(xml);
        var rates = new ExchangeRates(parsed);

        parsed.Should().HaveCount(4);
        rates.Convert(110m, "USD", "EUR", new DateOnly(2026, 11, 27)).Should().Be(100m);
        rates.Convert(55m, "TRY", "USD", new DateOnly(2026, 11, 29)).Should().Be(1.1m, "Sunday uses Friday's rates");
        rates.Convert(10m, "EUR", "EUR", new DateOnly(2026, 11, 29)).Should().Be(10m);
        rates.Convert(10m, "SAR", "USD", new DateOnly(2026, 11, 29)).Should().BeNull();
        rates.Convert(10m, "USD", "TRY", new DateOnly(2026, 10, 1)).Should().BeNull("no rate within the look back");
    }

    [Fact]
    public void RevenueCat_ShouldReadProjectsOverviewAndTheRevenueMeasure()
    {
        RevenueCatResponses.Projects("""{"object":"list","items":[{"object":"project","id":"proj1a","name":"Mola","created_at":1}],"next_page":null}""")
                           .Should().Equal(new RevenueCatProject("proj1a", "Mola"));

        var overview = RevenueCatResponses.Overview("""{"object":"overview_metrics","currency":"USD","metrics":[{"object":"overview_metric","id":"mrr","name":"MRR","unit":"$","period":"P28D","value":1234.5},{"id":"active_trials","name":"Active Trials","unit":"#","period":"P0D","value":12}]}""");

        overview.Currency.Should().Be("USD");
        RevenueCatResponses.Value(overview.Metrics, RevenueCatResponses.Mrr).Should().Be(1234.5m);
        RevenueCatResponses.Value(overview.Metrics, RevenueCatResponses.ActiveTrials).Should().Be(12);
        RevenueCatResponses.Value(overview.Metrics, RevenueCatResponses.ActiveSubscriptions).Should().BeNull();

        var daily = RevenueCatResponses.DailyRevenue("""{"object":"chart_data","resolution":"day","measures":[{"display_name":"Transactions","unit":"#"},{"display_name":"Revenue","unit":"$"}],"values":[{"cohort":1795996800,"measure":1,"value":42.5},{"cohort":1795996800,"measure":0,"value":7},{"cohort":1796083200,"measure":1,"value":10}]}""");

        daily.Should().HaveCount(2);
        daily[new DateOnly(2026, 11, 30)].Should().Be(42.5m);
    }

    [Theory]
    [InlineData("85012345", "85012345")]
    [InlineData(" 85012345 ", "85012345")]
    [InlineData("", "")]
    [InlineData("85-0123", null)]
    [InlineData("12", null)]
    public void VendorNumber_ShouldBeDigits(string value, string normalized) => RevenueRules.NormalizeVendorNumber(value).Should().Be(normalized);

    [Fact]
    public void Period_ShouldEndYesterday_AndComparePreviousOfTheSameLength()
    {
        var (from, to, previousFrom, previousTo) = RevenueRules.Period(new DateOnly(2026, 12, 1), null, null, 7);

        (from, to, previousFrom, previousTo).Should().Be((new DateOnly(2026, 11, 24), new DateOnly(2026, 11, 30), new DateOnly(2026, 11, 17), new DateOnly(2026, 11, 23)));
        RevenueRules.Change(150m, 100m).Should().Be(0.5);
        RevenueRules.Change(150m, null).Should().BeNull();
        RevenueRules.IsReportingCurrency("TRY").Should().BeTrue();
        RevenueRules.IsReportingCurrency("XYZ").Should().BeFalse();
    }

    [Fact]
    public void Report_ShouldConvertEachDay_NameUnconvertedCurrencies_AndCompare()
    {
        var day = new DateOnly(2026, 11, 30);
        var rates = new ExchangeRates([new EuroRate(day, "USD", 1.1m), new EuroRate(day, "TRY", 55m), new EuroRate(day.AddDays(-7), "USD", 1.1m)]);
        RevenueDay Row(DateOnly date, int? app, string currency, decimal proceeds, bool estimated = false)
            => new() { AppId = app, Date = date, Country = "TR", Store = StoreKind.Apple, ProductType = RevenueProductType.Subscription, Units = 1, CustomerCurrency = currency, CustomerAmount = proceeds, ProceedsCurrency = currency, ProceedsAmount = proceeds, Estimated = estimated };

        var report = RevenueReports.Build([Row(day, 1, "TRY", 55m), Row(day, 2, "USD", 11m, estimated: true), Row(day, 1, "SAR", 10m), Row(day.AddDays(-7), 1, "USD", 5.5m)],
                                          rates, "USD", day, day, day.AddDays(-7), day.AddDays(-7), new Dictionary<int, string> { [1] = "Mola", [2] = "Pusula" });

        report.Proceeds.Should().Be(12.1m);
        report.PreviousProceeds.Should().Be(5.5m);
        report.ProceedsChange.Should().BeApproximately(1.2, 0.0001);
        report.Unconverted.Should().Equal("SAR");
        report.Estimated.Should().BeTrue();
        report.ByApp.Select(a => (a.Key, a.Label, a.Proceeds)).Should().Equal(("2", "Pusula", 11m), ("1", "Mola", 1.1m));
        report.Daily.Should().ContainSingle().Which.ByApp[1].Should().Be(1.1m);
    }

    [Fact]
    public void Dashboard_ShouldBuildFiguresAndAttention()
    {
        var day = new DateOnly(2026, 11, 30);
        var revenue = new RevenueReportDto
        {
            Currency = "USD",
            Proceeds = 100m,
            PreviousProceeds = 50m,
            Units = 10,
            PreviousUnits = 5,
            Daily = [new RevenueDayDto { Date = day, Proceeds = 100m, ByApp = new() { [1] = 100m } }],
            ByApp = [new RevenueSliceDto { Key = "1", Proceeds = 100m }],
            PreviousByApp = [new RevenueSliceDto { Key = "1", Proceeds = 50m }],
        };
        var metrics = new List<StoreMetric>
        {
            new() { Date = day, PageViews = 200, Downloads = 20, StoreApp = new StoreApp { AppId = 1 } },
            new() { Date = day.AddDays(-1), PageViews = 100, Downloads = 5, StoreApp = new StoreApp { AppId = 1 } },
        };
        var reviews = new List<StoreReview> { new() { AppId = 1, Rating = 5, ReviewDate = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) }, new() { AppId = 1, Rating = 3, ReviewDate = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) } };
        var versions = new List<AppVersionState>
        {
            new() { AppId = 1, Store = StoreKind.Apple, VersionString = "2.0", State = "READY_FOR_SALE", ChangedDate = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc) },
            new() { AppId = 1, Store = StoreKind.Apple, VersionString = "2.1", State = "WAITING_FOR_REVIEW", ChangedDate = new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc) },
        };

        var dashboard = DashboardFigures.Build(day, day, day.AddDays(-1), day.AddDays(-1), revenue, [new App { Id = 1, Name = "Mola" }], metrics, reviews, versions);

        dashboard.Revenue.Change.Should().Be(1.0);
        dashboard.Downloads.Value.Should().Be(20);
        dashboard.Downloads.Previous.Should().Be(5);
        dashboard.Conversion.Value.Should().Be(0.1m);
        dashboard.AverageRating.Value.Should().Be(4m);
        dashboard.Daily.Should().ContainSingle().Which.DownloadsByApp[1].Should().Be(20);
        var app = dashboard.Apps.Should().ContainSingle().Subject;
        app.Versions.Should().ContainSingle().Which.State.Should().Be("WAITING_FOR_REVIEW");
        app.LastReleaseDate.Should().Be(new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc));

        var now = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var attention = DashboardFigures.Attention(new Dictionary<int, string> { [1] = "Mola" },
                                                   [new RejectionCase { Id = 9, AppId = 1, Store = StoreKind.Apple, VersionString = "2.1", OpenedDate = now.AddDays(-1) }],
                                                   [new ChangePlan { Id = 4, AppId = 1, Title = "Release 2.1", ExpiryDate = now.AddDays(1) }],
                                                   [new StoreConnection { Id = 3, Name = "Partner Center", Status = ConnectionStatus.Verified, SecretExpiryDate = now.AddDays(10) }],
                                                   [],
                                                   [new PackageAlert { Id = 1, OpenedDate = now }],
                                                   [new EasBuild { Id = 2, AppId = 1, Platform = EasPlatform.Ios, Profile = "production", ErrorMessage = "Pod install failed", FinishedDate = now.AddHours(-2) }],
                                                   now);

        attention.Select(a => a.Kind).Should().Equal("eas", "rejection", "credential", "plan", "package");
        attention.Single(a => a.Kind == "rejection").Link.Should().Be("/apps/1/rejections/9");
    }

    [Fact]
    public void StillFailing_ShouldDropFailuresALaterRunFixedAndOnesOfDeletedApps()
    {
        var day = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
        var names = new Dictionary<int, string> { [1] = "Sousial", [3] = "Dump" };
        StoreJob Job(long id, StoreJobKind kind, StoreKind store, int? appId, int hours) => new() { Id = id, Kind = kind, Store = store, AppId = appId, EndDate = day.AddHours(hours) };
        var failed = new[]
        {
            Job(1, StoreJobKind.SyncApps, StoreKind.Google, null, 0),
            Job(2, StoreJobKind.SyncReviews, StoreKind.Apple, 1, 0),
            Job(3, StoreJobKind.SyncReviews, StoreKind.Apple, 3, 5),
            Job(4, StoreJobKind.SyncReviews, StoreKind.Chrome, 17, 0),
        };
        var succeeded = new[]
        {
            Job(0, StoreJobKind.SyncApps, StoreKind.Google, null, 2),
            Job(0, StoreJobKind.SyncReviews, StoreKind.Apple, 1, 1),
            Job(0, StoreJobKind.SyncReviews, StoreKind.Apple, 3, 1),
            Job(0, StoreJobKind.SyncReviews, StoreKind.Google, 3, 9),
        };

        var still = DashboardFigures.StillFailing(failed, succeeded, names);

        still.Select(j => j.Id).Should().Equal([3L], "1 and 2 were fixed by a later run of the same kind, store and app; 4 belongs to a deleted app; 3 failed after its last success");
    }
}
