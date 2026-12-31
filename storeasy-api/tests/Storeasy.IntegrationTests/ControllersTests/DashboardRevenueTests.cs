using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Enums;
using Storeasy.Domain.JsonModels;
using Storeasy.Infrastructure.Revenue;
using Storeasy.IntegrationTests.TestBase;
using Storeasy.IntegrationTests.TestBase.Fakes;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Storeasy.IntegrationTests.ControllersTests;

[Collection(nameof(StoreasyApiCollection))]
[Trait("Controller Integration Tests", "Dashboard and revenue: App Store and Google Play sales reports read with the existing connections, ECB conversion, the dashboard and revenue reports, RevenueCat apart, vendor number and reporting currency, over REST and MCP; against fakes.")]
public class DashboardRevenueTests(StoreasyApiFactory factory) : IntakeTestBase(factory)
{
    private const string _appleHeader = "Provider\tProvider Country\tSKU\tDeveloper\tTitle\tVersion\tProduct Type Identifier\tUnits\tDeveloper Proceeds\tBegin Date\tEnd Date\tCustomer Currency\tCountry Code\tCurrency of Proceeds\tApple Identifier\tCustomer Price\tPromo Code\tParent Identifier";

    private static readonly DateOnly _yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

    private FakeRevenueGateway Revenue => _factory.Revenue;

    private static string Us(DateOnly day) => day.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

    private static byte[] Zip(string name, string text)
    {
        using var stream = new MemoryStream();

        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(archive.CreateEntry(name).Open(), Encoding.UTF8);

            writer.Write(text);
        }

        return stream.ToArray();
    }

    private void Rates()
    {
        var days = Enumerable.Range(0, 120).Select(i => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-i));

        Revenue.EuroRates = "<?xml version=\"1.0\" encoding=\"UTF-8\"?><gesmes:Envelope xmlns:gesmes=\"http://www.gesmes.org/xml/2002-08-01\" xmlns=\"http://www.ecb.int/vocabulary/2002-08-01/eurofxref\"><Cube>"
                            + string.Concat(days.Select(d => $"<Cube time=\"{d:yyyy-MM-dd}\"><Cube currency=\"USD\" rate=\"1.10\"/><Cube currency=\"TRY\" rate=\"50.00\"/></Cube>"))
                            + "</Cube></gesmes:Envelope>";
    }

    private async Task<(Org Org, Record Apple, Record Google, string Vendor, string Bucket, string AppleId, string Package)> SetupAsync()
    {
        var org = await NewOrgAsync();
        var appleId = $"{Random.Shared.NextInt64(1000000000, 9999999999)}";
        var package = $"com.{org.Suffix}.mola";
        var (apple, google) = await NewAppAsync(org, appleId, package);
        var vendor = $"8{Random.Shared.Next(1000000, 9999999)}";
        var bucket = $"pubsite_prod_rev_{TestApi.Unique()}";
        var month = new DateOnly(_yesterday.Year, _yesterday.Month, 1);
        var previous = month.AddMonths(-1);

        Rates();
        Revenue.AppleReports[$"{vendor}|{_yesterday:yyyy-MM-dd}"] = string.Join('\n',
            _appleHeader,
            $"APPLE\tUS\tMOLA-{appleId}\tKuzey\tMola\t1.0\t1F\t3\t2.10\t{Us(_yesterday)}\t{Us(_yesterday)}\tEUR\tDE\tEUR\t{appleId}\t2.99\t\t",
            $"APPLE\tUS\tmola.pro\tKuzey\tmola.pro\t\tIAY\t2\t3.50\t{Us(_yesterday)}\t{Us(_yesterday)}\tTRY\tTR\tTRY\t6600000001\t149.99\t\tMOLA-{appleId}",
            $"APPLE\tUS\tMOLA-{appleId}\tKuzey\tMola\t1.0\t7\t40\t0\t{Us(_yesterday)}\t{Us(_yesterday)}\tUSD\tUS\tUSD\t{appleId}\t0\t\t");
        Revenue.PlayFiles[$"{bucket}|{SalesReports.PlaySalesFile(month)}"] = Zip("salesreport.csv",
            "Order Number,Order Charged Date,Order Charged Timestamp,Financial Status,Device Model,Product Title,Package ID,Product Type,SKU ID,Currency of Sale,Item Price,Taxes Collected,Charged Amount,City of Buyer,State of Buyer,Postcode of Buyer,Country of Buyer\n"
            + $"GPA.1,{_yesterday:yyyy-MM-dd},1,Charged,Pixel,Pro,{package},subscription,pro,TRY,100.00,18.00,118.00,,,,TR\n");
        Revenue.PlayFiles[$"{bucket}|{SalesReports.PlayEarningsFile(previous)}"] = Zip("earnings.csv",
            "Description,Transaction Date,Transaction Time,Tax Type,Transaction Type,Refund Type,Product Title,Package ID,Product Type,SKU ID,Hardware,Buyer Country,Buyer State,Buyer Postcode,Buyer Currency,Amount (Buyer Currency),Currency Conversion Rate,Merchant Currency,Amount (Merchant Currency)\n"
            + $"GPA.0,\"{previous.AddDays(14).ToString("MMM d, yyyy", CultureInfo.InvariantCulture)}\",10:00 AM PST,,Charge,,Pro,{package},subscription,pro,Pixel,TR,,,TRY,100.00,0.029,USD,2.90\n"
            + $"GPA.0,\"{previous.AddDays(14).ToString("MMM d, yyyy", CultureInfo.InvariantCulture)}\",10:00 AM PST,,Google fee,,Pro,{package},subscription,pro,Pixel,TR,,,TRY,-15.00,0.029,USD,-0.44\n");

        return (org, apple, google, vendor, bucket, appleId, package);
    }

    private async Task SyncAsync(Org org)
    {
        var (http, jobs) = await org.Owner.Client.PostAsync<List<long>>("dashboard/revenue/sync", new { organizationId = org.OrganizationId });

        http.StatusCode.Should().Be(HttpStatusCode.OK, jobs.MessagesToString());

        foreach (var job in jobs.Data)
            await WaitForJobAsync(job);
    }

    private async Task<McpClient> ConnectAsync(string token)
    {
        var http = _factory.CreateClient();
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress, "/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" },
        }, http, NullLoggerFactory.Instance, ownsHttpClient: true);

        return await McpClient.CreateAsync(transport, cancellationToken: TestContext.Current.CancellationToken);
    }

    private static string Text(CallToolResult result) => string.Join("\n", result.Content.OfType<TextContentBlock>().Select(c => c.Text));

    [Fact]
    public async Task SalesReports_ShouldBeReadConvertedAndShown_WithoutCountingTwice()
    {
        // Arrange
        var (org, apple, _, vendor, bucket, _, _) = await SetupAsync();
        var editor = await MemberAsync(org, OrgRole.Editor);

        // Act
        var (editorHttp, _) = await editor.Client.PutAsync<string>("dashboard/revenue/vendor-number", new { organizationId = org.OrganizationId, connectionId = org.AppleConnectionId, vendorNumber = vendor });
        var (wrongStore, _) = await org.Owner.Client.PutAsync<string>("dashboard/revenue/vendor-number", new { organizationId = org.OrganizationId, connectionId = org.GoogleConnectionId, vendorNumber = vendor });
        var (invalid, _) = await org.Owner.Client.PutAsync<string>("dashboard/revenue/vendor-number", new { organizationId = org.OrganizationId, connectionId = org.AppleConnectionId, vendorNumber = "VN-1" });
        var (vendorHttp, saved) = await org.Owner.Client.PutAsync<string>("dashboard/revenue/vendor-number", new { organizationId = org.OrganizationId, connectionId = org.AppleConnectionId, vendorNumber = vendor });
        await org.Owner.Client.PutAsync<string>("store-metrics/google/bucket", new { organizationId = org.OrganizationId, connectionId = org.GoogleConnectionId, bucket = $"gs://{bucket}" });
        await SyncAsync(org);
        await SyncAsync(org);
        var (sourcesHttp, sources) = await org.Owner.Client.GetAsync<RevenueSourcesDto>($"dashboard/revenue/sources?organizationId={org.OrganizationId}");
        var (_, report) = await org.Owner.Client.GetAsync<RevenueReportDto>($"dashboard/revenue?organizationId={org.OrganizationId}&days=90");
        var (_, appReport) = await org.Owner.Client.GetAsync<RevenueReportDto>($"dashboard/revenue?organizationId={org.OrganizationId}&appId={apple.AppId}&days=7&productType={(int)RevenueProductType.Subscription}");
        var (currencyHttp, _) = await org.Owner.Client.PutAsync<string>("dashboard/revenue/currency", new { organizationId = org.OrganizationId, currency = "TRY" });
        var (badCurrency, _) = await org.Owner.Client.PutAsync<string>("dashboard/revenue/currency", new { organizationId = org.OrganizationId, currency = "XYZ" });
        var (_, inLira) = await org.Owner.Client.GetAsync<RevenueReportDto>($"dashboard/revenue?organizationId={org.OrganizationId}&days=90");
        var (dashboardHttp, dashboard) = await org.Owner.Client.GetAsync<DashboardDto>($"dashboard/summary?organizationId={org.OrganizationId}&days=90");
        var (foreignHttp, foreign) = await (await NewOrgAsync()).Owner.Client.GetAsync<RevenueReportDto>($"dashboard/revenue?organizationId={org.OrganizationId}&days=90");
        var audit = await _factory.DbAsync(db => db.StoreAuditLogs.Where(a => a.OrganizationId == org.OrganizationId).Select(a => a.Action).ToListAsync());

        // Assert
        editorHttp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        wrongStore.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        vendorHttp.StatusCode.Should().Be(HttpStatusCode.OK, saved.MessagesToString());
        sourcesHttp.StatusCode.Should().Be(HttpStatusCode.OK);
        sources.Data.Feeds.Where(f => f.Supported).Should().HaveCount(2).And.OnlyContain(f => f.Status == MetricFeedStatus.Active);
        sources.Data.Feeds.Single(f => f.Store == StoreKind.Apple).VendorNumber.Should().Be(vendor);
        Revenue.Reads.Count(r => r.StartsWith($"apple|{vendor}|", StringComparison.Ordinal)).Should().BeGreaterThan(80, "the first read goes back 90 days");

        // Apple: 3 x 2.10 EUR and 2 x 3.50 TRY; Play: 100 TRY less 15% (estimated) and 2.46 USD of earnings. USD = 1.10 EUR, 50 TRY.
        var expected = 6.30m * 1.10m + 7m / 50m * 1.10m + 85m / 50m * 1.10m + 2.46m;
        report.Data.Proceeds.Should().BeApproximately(expected, 0.02m, "a second sync replaces the days it reads instead of adding them");
        report.Data.Estimated.Should().BeTrue();
        report.Data.ByApp.Should().ContainSingle().Which.Key.Should().Be(apple.AppId.ToString(CultureInfo.InvariantCulture));
        report.Data.ByStore.Select(s => s.Key).Should().BeEquivalentTo("Apple", "Google");
        report.Data.ByCountry.Select(s => s.Key).Should().BeEquivalentTo("DE", "TR");
        appReport.Data.Proceeds.Should().BeApproximately(7m / 50m * 1.10m + 85m / 50m * 1.10m, 0.02m);
        currencyHttp.StatusCode.Should().Be(HttpStatusCode.OK);
        badCurrency.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        inLira.Data.Currency.Should().Be("TRY");
        inLira.Data.Proceeds.Should().BeApproximately(expected / 1.10m * 50m, 1m);
        dashboardHttp.StatusCode.Should().Be(HttpStatusCode.OK, dashboard.MessagesToString());
        dashboard.Data.HasRevenueSource.Should().BeTrue();
        dashboard.Data.Revenue.Value.Should().BeApproximately(inLira.Data.Proceeds, 0.01m);
        dashboard.Data.Apps.Should().ContainSingle(a => a.AppId == apple.AppId).Which.Revenue.Value.Should().BeGreaterThan(0);
        dashboard.Data.Daily.Should().HaveCount(90);
        foreignHttp.StatusCode.Should().Be(HttpStatusCode.NotFound, foreign?.MessagesToString());
        audit.Should().Contain([AuditAction.VendorNumberUpdated, AuditAction.ReportingCurrencyUpdated]);
    }

    [Fact]
    public async Task RefusedKey_ShouldSayWhichRoleIsMissing()
    {
        var (org, _, _, vendor, _, _, _) = await SetupAsync();
        Revenue.Failures[vendor] = new StoreCallException("403: The API key in the request is not allowed to access this resource.", 403, false);

        await org.Owner.Client.PutAsync<string>("dashboard/revenue/vendor-number", new { organizationId = org.OrganizationId, connectionId = org.AppleConnectionId, vendorNumber = vendor });
        await SyncAsync(org);
        var (_, sources) = await org.Owner.Client.GetAsync<RevenueSourcesDto>($"dashboard/revenue/sources?organizationId={org.OrganizationId}");

        var apple = sources.Data.Feeds.Single(f => f.Store == StoreKind.Apple);
        apple.Status.Should().Be(MetricFeedStatus.AccessDenied);
        apple.LastError.Should().Contain("Sales, Finance or Admin role");
        sources.Data.Feeds.Single(f => f.Store == StoreKind.Google).Status.Should().Be(MetricFeedStatus.NeedsSetup, "no bucket yet");
    }

    [Fact]
    public async Task RevenueCat_ShouldBeLinkedAndShownApart_AndReadOverMcp()
    {
        // Arrange
        var (org, apple, _, _, _, _, _) = await SetupAsync();
        var editor = await MemberAsync(org, OrgRole.Editor);
        var key = $"sk_{Guid.NewGuid():N}";
        var project = $"proj{TestApi.Unique()}";

        _factory.RevenueCat.Projects[key] = [new RevenueCatProject(project, "Mola"), new RevenueCatProject($"{project}x", "Other")];
        _factory.RevenueCat.Overviews[project] = new RevenueCatOverview("USD",
        [
            new RevenueCatMetric { Id = "mrr", Name = "MRR", Unit = "$", Period = "P28D", Value = 1200m },
            new RevenueCatMetric { Id = "active_subscriptions", Name = "Active Subscriptions", Unit = "#", Period = "P0D", Value = 300 },
            new RevenueCatMetric { Id = "active_trials", Name = "Active Trials", Unit = "#", Period = "P0D", Value = 25 },
        ]);
        _factory.RevenueCat.Daily[project] = new() { [_yesterday] = 40m, [_yesterday.AddDays(-1)] = 35m };

        // Act
        var (badKey, _) = await org.Owner.Client.PostAsync<RevenueCatConnectionDto>("dashboard/revenuecat/connection", new { organizationId = org.OrganizationId, key = "sk_not_a_real_key_000" });
        var (editorKey, _) = await editor.Client.PostAsync<RevenueCatConnectionDto>("dashboard/revenuecat/connection", new { organizationId = org.OrganizationId, key });
        var (keyHttp, connection) = await org.Owner.Client.PostAsync<RevenueCatConnectionDto>("dashboard/revenuecat/connection", new { organizationId = org.OrganizationId, key });
        var (_, projects) = await org.Owner.Client.GetAsync<List<RevenueCatProjectDto>>($"dashboard/revenuecat/projects?organizationId={org.OrganizationId}");
        var (linkHttp, linked) = await org.Owner.Client.PutAsync<RevenueCatProjectDto>("dashboard/revenuecat/project", new { organizationId = org.OrganizationId, appId = apple.AppId, projectId = project });
        var other = await NewOrgAsync();
        var (otherApp, _) = await NewAppAsync(other, $"{Random.Shared.NextInt64(1000000000, 9999999999)}");
        var (foreignLink, _) = await org.Owner.Client.PutAsync<RevenueCatProjectDto>("dashboard/revenuecat/project", new { organizationId = org.OrganizationId, appId = otherApp.AppId, projectId = project });
        await SyncAsync(org);
        var (_, dashboard) = await org.Owner.Client.GetAsync<DashboardDto>($"dashboard/summary?organizationId={org.OrganizationId}&days=7");
        var sealedKey = await _factory.DbAsync(db => db.RevenueCatConnections.Where(c => c.OrganizationId == org.OrganizationId).Select(c => c.EncryptedSecret).SingleAsync());
        await using var mcp = await ConnectAsync(await PatAsync(org.Owner, org.OrganizationId, readOnly: true));
        var ct = TestContext.Current.CancellationToken;
        var dashboardTool = await mcp.CallToolAsync("dashboard_get", new Dictionary<string, object> { ["days"] = 7 }, cancellationToken: ct);
        var revenueTool = await mcp.CallToolAsync("revenue_get", new Dictionary<string, object> { ["appId"] = apple.AppId, ["days"] = 7 }, cancellationToken: ct);
        var sourcesTool = await mcp.CallToolAsync("revenue_sources_get", new Dictionary<string, object>(), cancellationToken: ct);

        // Assert
        badKey.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        editorKey.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        keyHttp.StatusCode.Should().Be(HttpStatusCode.OK, connection.MessagesToString());
        connection.Data.Fingerprint.Should().EndWith("(2 projects)").And.NotContain(key);
        Encoding.UTF8.GetString(sealedKey).Should().NotContain(key);
        projects.Data.Should().HaveCount(2);
        linkHttp.StatusCode.Should().Be(HttpStatusCode.OK, linked.MessagesToString());
        foreignLink.StatusCode.Should().Be(HttpStatusCode.NotFound);
        dashboard.Data.RevenueCat.Mrr.Should().Be(1200m);
        dashboard.Data.RevenueCat.ActiveSubscriptions.Should().Be(300);
        dashboard.Data.RevenueCat.ActiveTrials.Should().Be(25);
        dashboard.Data.RevenueCat.PeriodRevenue.Should().Be(75m);
        dashboard.Data.Revenue.Value.Should().BeLessThan(75m, "RevenueCat is never added to the store revenue");
        dashboard.Data.Apps.Single(a => a.AppId == apple.AppId).RevenueCat.Mrr.Should().Be(1200m);
        dashboardTool.IsError.Should().NotBe(true, Text(dashboardTool));
        JsonDocument.Parse(Text(dashboardTool)).RootElement.GetProperty("data").GetProperty("revenueCat").GetProperty("mrr").GetDecimal().Should().Be(1200m);
        revenueTool.IsError.Should().NotBe(true, Text(revenueTool));
        sourcesTool.IsError.Should().NotBe(true, Text(sourcesTool));
        Text(sourcesTool).Should().NotContain(key);
    }

    private const string _subscriptionHeader = "App Name\tApp Apple ID\tSubscription Name\tSubscription Apple ID\tSubscription Group ID\tStandard Subscription Duration\tSubscription Offer Name\tPromotional Offer ID\tCustomer Price\tCustomer Currency\tDeveloper Proceeds\tProceeds Currency\tPreserved Pricing\tProceeds Reason\tClient\tDevice\tState\tCountry\tActive Standard Price Subscriptions\tActive Free Trial Introductory Offer Subscriptions\tActive Pay Up Front Introductory Offer Subscriptions\tActive Pay as You Go Introductory Offer Subscriptions\tMarketing Opt-Ins\tBilling Retry\tGrace Period";
    private const string _eventHeader = "Event Date\tEvent\tApp Name\tApp Apple ID\tSubscription Name\tSubscription Apple ID\tSubscription Group ID\tStandard Subscription Duration\tSubscription Offer Type\tConsecutive Paid Periods\tCountry\tQuantity";

    private static string Subscriptions(string appleId, int monthly, int yearly, int trials)
        => string.Join('\n',
                       _subscriptionHeader,
                       $"Mola\t{appleId}\tPro Monthly\t6600000001\t21\t1 Month\t\t\t10.00\tUSD\t7.00\tUSD\t\t\t\tiPhone\t\tUS\t{monthly}\t{trials}\t2\t0\t0\t3\t1",
                       $"Mola\t{appleId}\tPro Yearly\t6600000002\t21\t1 Year\t\t\t60.00\tEUR\t48.00\tEUR\t\t\t\tiPhone\t\tDE\t{yearly}\t0\t0\t0\t0\t0\t0");

    private static string Event(string appleId, string name, string offerType, int periods, int quantity)
        => $"{_yesterday:yyyy-MM-dd}\t{name}\tMola\t{appleId}\tPro Monthly\t6600000001\t21\t1 Month\t{offerType}\t{periods}\tUS\t{quantity}";

    [Fact]
    public async Task SubscriptionReports_ShouldBeShownApart_AndReplacedOnTheNextRead()
    {
        // Arrange
        var (org, apple, _, vendor, _, appleId, _) = await SetupAsync();
        var before = _yesterday.AddDays(-7);

        Revenue.AppleSubscriptions[$"{vendor}|{before:yyyy-MM-dd}"] = Subscriptions(appleId, monthly: 90, yearly: 10, trials: 5);
        Revenue.AppleSubscriptions[$"{vendor}|{_yesterday:yyyy-MM-dd}"] = Subscriptions(appleId, monthly: 100, yearly: 12, trials: 8);
        Revenue.AppleSubscriptionEvents[$"{vendor}|{_yesterday:yyyy-MM-dd}"] = string.Join('\n',
            _eventHeader,
            Event(appleId, "Subscribe", "", 1, 9),
            Event(appleId, "Start Introductory Offer", "Free Trial", 0, 10),
            Event(appleId, "Paid Subscription from Introductory Offer", "Free Trial", 1, 4),
            Event(appleId, "Cancel", "", 3, 5),
            Event(appleId, "Cancel", "Free Trial", 0, 6),
            Event(appleId, "Refund", "", 1, 1));

        // Act: saving the vendor number queues the first read.
        await org.Owner.Client.PutAsync<string>("dashboard/revenue/vendor-number", new { organizationId = org.OrganizationId, connectionId = org.AppleConnectionId, vendorNumber = vendor });
        await WaitForQueuedJobsAsync(org.OrganizationId, StoreJobKind.SyncRevenue);
        await SyncAsync(org);
        await SyncAsync(org);
        var (_, dashboard) = await org.Owner.Client.GetAsync<DashboardDto>($"dashboard/summary?organizationId={org.OrganizationId}&days=7");
        var (_, report) = await org.Owner.Client.GetAsync<RevenueReportDto>($"dashboard/revenue?organizationId={org.OrganizationId}&appId={apple.AppId}&days=7");
        var (_, byCountry) = await org.Owner.Client.GetAsync<RevenueReportDto>($"dashboard/revenue?organizationId={org.OrganizationId}&days=7&country=DE");
        var (_, sources) = await org.Owner.Client.GetAsync<RevenueSourcesDto>($"dashboard/revenue/sources?organizationId={org.OrganizationId}");

        // Assert: 100 x 7 USD and 12 x 48 EUR a year (1 EUR = 1.10 USD) of proceeds; 100 x 10 USD and 12 x 60 EUR a year of sales.
        var total = dashboard.Data.Subscriptions;
        total.Date.Should().Be(_yesterday);
        total.ActiveSubscriptions.Should().Be(112);
        total.PreviousActiveSubscriptions.Should().Be(100);
        total.ActiveTrials.Should().Be(8);
        total.PaidOffers.Should().Be(2);
        total.BillingRetry.Should().Be(3);
        total.GracePeriod.Should().Be(1);
        total.MrrProceeds.Should().Be(700m + 48m * 1.10m);
        total.MrrSales.Should().Be(1000m + 60m * 1.10m);
        total.NewSubscriptions.Should().Be(9, "a second read replaces the days");
        total.TrialConversion.Should().Be(0.4);
        total.Cancellations.Should().Be(5);
        total.TrialCancellations.Should().Be(6);
        total.Churn.Should().BeApproximately(5d / 102, 0.0001);
        total.Refunds.Should().Be(1);
        total.Products.Select(p => p.Name).Should().Equal("Pro Monthly", "Pro Yearly");
        dashboard.Data.Apps.Single(a => a.AppId == apple.AppId).Subscriptions.ActiveSubscriptions.Should().Be(112);
        dashboard.Data.Revenue.Value.Should().BeLessThan(20m, "the subscription reports are never added to the store revenue");
        report.Data.Subscriptions.Events.Single(e => e.Name == "Cancel").Quantity.Should().Be(11);
        byCountry.Data.Subscriptions.Should().BeNull("the counts are not kept by country");
        sources.Data.Feeds.Single(f => f.Store == StoreKind.Apple).Should().BeEquivalentTo(new { Status = MetricFeedStatus.Active, SubscriptionLatestDate = (DateOnly?)_yesterday, SubscriptionError = (string)null }, o => o.ExcludingMissingMembers());
        var reads = Revenue.Reads.Where(r => r.StartsWith($"subscription|{vendor}|", StringComparison.Ordinal)).ToList();
        reads.Distinct().Should().HaveCount(90, "the first report starts the backfill");
        reads.Should().HaveCountLessThan(2 * 90, "later reads start a week before the last day asked for");
    }

    [Fact]
    public async Task SubscriptionReports_ShouldStayQuietWithoutSubscriptions_AndNeverStopTheSalesReport()
    {
        // Arrange
        var (org, _, _, vendor, _, _, _) = await SetupAsync();
        var (failing, _, _, otherVendor, _, _, _) = await SetupAsync();

        Revenue.SubscriptionFailures[otherVendor] = new StoreCallException("400: The version parameter you have specified is invalid.", 400, false);

        // Act
        await org.Owner.Client.PutAsync<string>("dashboard/revenue/vendor-number", new { organizationId = org.OrganizationId, connectionId = org.AppleConnectionId, vendorNumber = vendor });
        await failing.Owner.Client.PutAsync<string>("dashboard/revenue/vendor-number", new { organizationId = failing.OrganizationId, connectionId = failing.AppleConnectionId, vendorNumber = otherVendor });
        await SyncAsync(org);
        await SyncAsync(failing);
        var (_, quiet) = await org.Owner.Client.GetAsync<RevenueSourcesDto>($"dashboard/revenue/sources?organizationId={org.OrganizationId}");
        var (_, dashboard) = await org.Owner.Client.GetAsync<DashboardDto>($"dashboard/summary?organizationId={org.OrganizationId}&days=7");
        var (_, noted) = await failing.Owner.Client.GetAsync<RevenueSourcesDto>($"dashboard/revenue/sources?organizationId={failing.OrganizationId}");

        // Assert
        var feed = quiet.Data.Feeds.Single(f => f.Store == StoreKind.Apple);
        feed.Status.Should().Be(MetricFeedStatus.Active);
        feed.SubscriptionLatestDate.Should().BeNull();
        feed.SubscriptionError.Should().BeNull();
        dashboard.Data.Subscriptions.Should().BeNull();
        Revenue.Reads.Should().NotContain(r => r.StartsWith($"subscription-event|{vendor}|", StringComparison.Ordinal));
        var broken = noted.Data.Feeds.Single(f => f.Store == StoreKind.Apple);
        broken.Status.Should().Be(MetricFeedStatus.Active, "the sales report was read");
        broken.LastError.Should().BeNull();
        broken.SubscriptionError.Should().Contain("version parameter");
    }

    [Fact]
    public async Task ExchangeRates_ShouldBeStoredOnce_WhenSeveralSyncsBringThemTogether()
    {
        // Arrange: days no other test stores.
        var first = new DateOnly(2001, 1, 1);
        List<ExchangeRate> Batch() => [.. Enumerable.Range(0, 200).Select(i => new ExchangeRate { Date = first.AddDays(i), Currency = "USD", PerEuro = 1.1m })];

        async Task<int> WriteAsync()
        {
            await using var scope = _factory.Services.CreateAsyncScope();

            return await scope.ServiceProvider.GetRequiredService<ExchangeRateWriter>().AddMissingAsync(Batch(), CancellationToken.None);
        }

        // Act
        var added = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(WriteAsync)));

        // Assert
        added.Sum().Should().Be(200);
    }

    [Fact]
    public async Task RevenueCat_ShouldKeepSeveralNamedKeysApart()
    {
        // Arrange
        var (org, first, _, _, _, _, _) = await SetupAsync();
        var (second, _) = await NewAppAsync(org, $"{Random.Shared.NextInt64(1000000000, 9999999999)}");
        var keyA = $"sk_{Guid.NewGuid():N}";
        var keyB = $"sk_{Guid.NewGuid():N}";
        var projectA = $"proj{TestApi.Unique()}a";
        var projectB = $"proj{TestApi.Unique()}b";
        RevenueCatOverview Mrr(decimal value) => new("USD", [new RevenueCatMetric { Id = "mrr", Name = "MRR", Unit = "$", Period = "P28D", Value = value }]);

        _factory.RevenueCat.Projects[keyA] = [new RevenueCatProject(projectA, "Mola")];
        _factory.RevenueCat.Projects[keyB] = [new RevenueCatProject(projectB, "Pusula")];
        _factory.RevenueCat.Overviews[projectA] = Mrr(100m);
        _factory.RevenueCat.Overviews[projectB] = Mrr(40m);

        object Body(string key = null, string name = null, int? connectionId = null) => new { organizationId = org.OrganizationId, key, name, connectionId };

        // Act: two keys, the same key again, a taken name, a rename without the key.
        var (_, a) = await org.Owner.Client.PostAsync<RevenueCatConnectionDto>("dashboard/revenuecat/connection", Body(keyA));
        var (_, b) = await org.Owner.Client.PostAsync<RevenueCatConnectionDto>("dashboard/revenuecat/connection", Body(keyB, "Second studio"));

        // A key saved before several were possible has no hash; it is still recognised.
        await _factory.DbAsync(db => db.RevenueCatConnections.Where(c => c.Id == a.Data.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.KeyHash, (string)null)));
        var (sameKey, _) = await org.Owner.Client.PostAsync<RevenueCatConnectionDto>("dashboard/revenuecat/connection", Body(keyA, "Again"));
        var (sameName, _) = await org.Owner.Client.PostAsync<RevenueCatConnectionDto>("dashboard/revenuecat/connection", Body(name: "second STUDIO", connectionId: a.Data.Id));
        var (renameHttp, renamed) = await org.Owner.Client.PostAsync<RevenueCatConnectionDto>("dashboard/revenuecat/connection", Body(name: "First studio", connectionId: a.Data.Id));
        var (foreign, _) = await (await NewOrgAsync()).Owner.Client.PostAsync<RevenueCatConnectionDto>("dashboard/revenuecat/connection", Body(name: "Mine", connectionId: a.Data.Id));
        var (_, projects) = await org.Owner.Client.GetAsync<List<RevenueCatProjectDto>>($"dashboard/revenuecat/projects?organizationId={org.OrganizationId}");
        await org.Owner.Client.PutAsync<RevenueCatProjectDto>("dashboard/revenuecat/project", new { organizationId = org.OrganizationId, appId = first.AppId, projectId = projectA });
        var (wrongKey, _) = await org.Owner.Client.PutAsync<RevenueCatProjectDto>("dashboard/revenuecat/project", new { organizationId = org.OrganizationId, appId = second.AppId, projectId = projectB, connectionId = a.Data.Id });
        await org.Owner.Client.PutAsync<RevenueCatProjectDto>("dashboard/revenuecat/project", new { organizationId = org.OrganizationId, appId = second.AppId, projectId = projectB, connectionId = b.Data.Id });
        await SyncAsync(org);

        // The first key stops working: the second is still read and listed.
        _factory.RevenueCat.Failures[keyA] = new StoreCallException("RevenueCat answered 401: invalid key", 401, false);
        _factory.RevenueCat.Overviews[projectB] = Mrr(55m);
        await SyncAsync(org);
        var (_, dashboard) = await org.Owner.Client.GetAsync<DashboardDto>($"dashboard/summary?organizationId={org.OrganizationId}&days=7");
        var (_, sources) = await org.Owner.Client.GetAsync<RevenueSourcesDto>($"dashboard/revenue/sources?organizationId={org.OrganizationId}");
        var (_, reachable) = await org.Owner.Client.GetAsync<List<RevenueCatProjectDto>>($"dashboard/revenuecat/projects?organizationId={org.OrganizationId}");
        var (ambiguous, _) = await org.Owner.Client.SendAsync<int>(HttpMethod.Delete, "dashboard/revenuecat/connection", new { organizationId = org.OrganizationId });
        var (removeHttp, _) = await org.Owner.Client.SendAsync<int>(HttpMethod.Delete, "dashboard/revenuecat/connection", new { organizationId = org.OrganizationId, connectionId = a.Data.Id });
        var (_, after) = await org.Owner.Client.GetAsync<RevenueSourcesDto>($"dashboard/revenue/sources?organizationId={org.OrganizationId}");

        // Assert
        a.Data.Name.Should().Be("Mola", "a key without a name takes its project's");
        b.Data.Name.Should().Be("Second studio");
        sameKey.StatusCode.Should().Be(HttpStatusCode.Conflict);
        sameName.StatusCode.Should().Be(HttpStatusCode.Conflict);
        renameHttp.StatusCode.Should().Be(HttpStatusCode.OK, renamed.MessagesToString());
        renamed.Data.Should().BeEquivalentTo(new { Name = "First studio", a.Data.Fingerprint }, o => o.ExcludingMissingMembers());
        foreign.StatusCode.Should().Be(HttpStatusCode.NotFound);
        projects.Data.Select(p => (p.Id, p.ConnectionId)).Should().BeEquivalentTo([(projectA, a.Data.Id), (projectB, b.Data.Id)]);
        wrongKey.StatusCode.Should().Be(HttpStatusCode.NotFound);
        dashboard.Data.Apps.Single(x => x.AppId == first.AppId).RevenueCat.Mrr.Should().Be(100m, "the last good read stays");
        dashboard.Data.Apps.Single(x => x.AppId == second.AppId).RevenueCat.Mrr.Should().Be(55m);
        sources.Data.RevenueCatConnections.Select(c => (c.Name, c.Status)).Should().Equal(("First studio", ConnectionStatus.Rejected), ("Second studio", ConnectionStatus.Verified));
        sources.Data.RevenueCatConnections[0].LastVerifyError.Should().Contain("401");
        sources.Data.RevenueCatLinks.Single(l => l.Id == projectA).SyncError.Should().NotBeNull();
        reachable.Data.Should().ContainSingle().Which.Id.Should().Be(projectB);
        ambiguous.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        removeHttp.StatusCode.Should().Be(HttpStatusCode.OK);
        after.Data.RevenueCatConnections.Should().ContainSingle().Which.Id.Should().Be(b.Data.Id);
        after.Data.RevenueCatLinks.Should().ContainSingle().Which.AppId.Should().Be(second.AppId);
    }
}
