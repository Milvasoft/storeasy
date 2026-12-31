using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Storeasy.Application.Dtos.StoreMetricDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Analytics;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Storefronts;
using Storeasy.IntegrationTests.TestBase;
using System.Globalization;
using System.Net;

namespace Storeasy.IntegrationTests.ControllersTests;

[Collection(nameof(StoreasyApiCollection))]
[Trait("Controller Integration Tests", "Downloads over all time: the stores' history read once and kept, the days after it added without counting twice, the own store, a failed history read and the organization scope; against fakes.")]
public class DownloadTotalsTests(StoreasyApiFactory factory) : IntakeTestBase(factory)
{
    private const string _appleHeader = "Provider\tProvider Country\tSKU\tDeveloper\tTitle\tVersion\tProduct Type Identifier\tUnits\tDeveloper Proceeds\tBegin Date\tEnd Date\tCustomer Currency\tCountry Code\tCurrency of Proceeds\tApple Identifier\tCustomer Price\tPromo Code\tParent Identifier";

    private static readonly DateOnly _today = DateOnly.FromDateTime(DateTime.UtcNow);
    private static readonly DateOnly _yesterday = _today.AddDays(-1);
    private static readonly DateOnly _closed = StoreMetricRules.ClosedThrough(_today);

    private static string AppleReport(string appleId, int units, DateOnly from, DateOnly to)
        => string.Join('\n',
                       _appleHeader,
                       $"APPLE\tUS\tSKU-{appleId}\tKuzey\tMola\t1.0\t1F\t{units}\t0\t{Us(from)}\t{Us(to)}\tUSD\tUS\tUSD\t{appleId}\t0\t\t",
                       $"APPLE\tUS\tSKU-{appleId}\tKuzey\tMola\t1.0\t7F\t1000\t0\t{Us(from)}\t{Us(to)}\tUSD\tUS\tUSD\t{appleId}\t0\t\t");

    private static string Us(DateOnly day) => day.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

    private static List<StoreMetricRow> PlayDays(params (DateOnly Day, long Downloads)[] days)
    {
        var rows = new StoreMetricAccumulator();

        foreach (var (day, downloads) in days)
            rows.Add(day, "TR", null, StoreMetricKind.Downloads, downloads);

        return rows.ToRows();
    }

    private async Task SyncAsync(Org org, string path)
    {
        var (http, jobs) = await org.Owner.Client.PostAsync<List<long>>(path, new { organizationId = org.OrganizationId });

        http.StatusCode.Should().Be(HttpStatusCode.OK, jobs.MessagesToString());

        foreach (var job in jobs.Data)
            await WaitForJobAsync(job);
    }

    private static async Task<DownloadTotalsDto> TotalsAsync(Org org, int? appId = null)
    {
        var (http, body) = await org.Owner.Client.GetAsync<DownloadTotalsDto>($"store-metrics/downloads?organizationId={org.OrganizationId}{(appId == null ? "" : $"&appId={appId}")}");

        http.StatusCode.Should().Be(HttpStatusCode.OK, body.MessagesToString());

        return body.Data;
    }

    [Fact]
    public async Task Downloads_ShouldAddTheStoresHistoryToTheRecentDays_WithoutCountingADayTwice()
    {
        // Arrange: two past years, the last closed month and two days, one of them inside the closed month.
        var org = await NewOrgAsync();
        var appleId = $"{Random.Shared.NextInt64(1000000000, 9999999999)}";
        var package = $"com.{org.Suffix}.mola";
        var (apple, google) = await NewAppAsync(org, appleId, package);
        var vendor = $"8{Random.Shared.Next(1000000, 9999999)}";
        var year = _today.Year;
        var closedMonth = new DateOnly(_closed.Year, _closed.Month, 1);

        _factory.Revenue.AppleReports[$"{vendor}|{year - 1}"] = AppleReport(appleId, 100, new DateOnly(year - 1, 1, 1), new DateOnly(year - 1, 12, 31));
        _factory.Revenue.AppleReports[$"{vendor}|{year - 3}"] = AppleReport(appleId, 20, new DateOnly(year - 3, 1, 1), new DateOnly(year - 3, 12, 31));
        _factory.Revenue.AppleReports[$"{vendor}|{_closed:yyyy-MM}"] = AppleReport(appleId, 7, closedMonth, _closed);
        _factory.Revenue.AppleReports[$"{vendor}|{_closed:yyyy-MM-dd}"] = AppleReport(appleId, 5, _closed, _closed);
        _factory.Revenue.AppleReports[$"{vendor}|{_yesterday:yyyy-MM-dd}"] = AppleReport(appleId, 3, _yesterday, _yesterday);
        _factory.StoreMetrics.DownloadMonths[package] = [new StoreDownloadMonth(closedMonth.AddYears(-4), 400), new StoreDownloadMonth(closedMonth, 40)];
        _factory.StoreMetrics.PlayRows[package] = PlayDays((_closed, 9), (_yesterday, 2));

        await org.Owner.Client.PutAsync<string>("dashboard/revenue/vendor-number", new { organizationId = org.OrganizationId, connectionId = org.AppleConnectionId, vendorNumber = vendor });
        await org.Owner.Client.PutAsync<string>("store-metrics/google/bucket", new { organizationId = org.OrganizationId, connectionId = org.GoogleConnectionId, bucket = "gs://pubsite_prod_rev_01234567890987654321" });
        await _factory.DbAsync(async db =>
        {
            db.StorefrontDownloadDays.Add(new StorefrontDownloadDay { OrganizationId = org.OrganizationId, AppId = apple.AppId, VersionCode = 1, Date = _yesterday, Downloads = 6 });
            await db.SaveChangesAsync();
        });

        // Act
        await SyncAsync(org, "dashboard/revenue/sync");
        await SyncAsync(org, "store-metrics/sync");
        var first = await TotalsAsync(org);
        var historyReads = _factory.Revenue.Reads.Count(r => r.StartsWith($"apple-period|{vendor}|", StringComparison.Ordinal));
        await SyncAsync(org, "dashboard/revenue/sync");
        await SyncAsync(org, "store-metrics/sync");
        var second = await TotalsAsync(org, apple.AppId);
        var stranger = await NewOrgAsync();
        var (foreignApp, _) = await stranger.Owner.Client.GetAsync<DownloadTotalsDto>($"store-metrics/downloads?organizationId={stranger.OrganizationId}&appId={apple.AppId}");
        var (foreignOrg, _) = await stranger.Owner.Client.GetAsync<DownloadTotalsDto>($"store-metrics/downloads?organizationId={org.OrganizationId}");

        // Assert: in January the last closed month and, on its first day, yesterday are part of last year's report.
        var appleTotal = 100 + 20 + (_closed.Year == year ? 7 : 0) + (_yesterday.Year == year ? 3 : 0);

        first.Apps.Should().ContainSingle().Which.AppId.Should().Be(google.AppId);
        first.Stores.Should().HaveCount(3);
        first.Stores.Single(s => s.Store == StoreKind.Apple).Should().Match<StoreDownloadTotalDto>(s => s.Downloads == appleTotal && s.Complete && s.Since == new DateOnly(year - 3, 1, 1));
        first.Stores.Single(s => s.Store == StoreKind.Google).Should().Match<StoreDownloadTotalDto>(s => s.Downloads == 442 && s.Complete && s.Since == closedMonth.AddYears(-4));
        first.Stores.Single(s => s.Store == null).Downloads.Should().Be(6);
        first.Downloads.Should().Be(appleTotal + 442 + 6);
        first.Complete.Should().BeTrue();
        second.Downloads.Should().Be(first.Downloads, "a second read changes nothing");
        _factory.Revenue.Reads.Count(r => r.StartsWith($"apple-period|{vendor}|", StringComparison.Ordinal)).Should().Be(historyReads, "closed periods are read once");
        _factory.StoreMetrics.HistoryReads.Count(r => r.AppId == package).Should().Be(1);
        foreignApp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        foreignOrg.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Act: the store is connected again, so last year's months and years are read over the ones that are there.
        await _factory.DbAsync(db => db.RevenueFeeds.Where(f => f.OrganizationId == org.OrganizationId).ExecuteUpdateAsync(s => s.SetProperty(f => f.DownloadsReadThrough, (DateOnly?)null)));
        await SyncAsync(org, "dashboard/revenue/sync");

        // Assert
        (await TotalsAsync(org)).Downloads.Should().Be(first.Downloads);
    }

    [Fact]
    public async Task FailedHistory_ShouldLeaveTheRecentDaysCounted_AndBeReadAgain()
    {
        // Arrange
        var org = await NewOrgAsync();
        var appleId = $"{Random.Shared.NextInt64(1000000000, 9999999999)}";
        await NewAppAsync(org, appleId, $"com.{org.Suffix}.mola");
        var vendor = $"8{Random.Shared.Next(1000000, 9999999)}";
        var lastYear = _today.Year - 1;

        _factory.Revenue.AppleReports[$"{vendor}|{lastYear}"] = AppleReport(appleId, 100, new DateOnly(lastYear, 1, 1), new DateOnly(lastYear, 12, 31));
        _factory.Revenue.AppleReports[$"{vendor}|{_yesterday:yyyy-MM-dd}"] = AppleReport(appleId, 3, _yesterday, _yesterday);
        _factory.Revenue.PeriodFailures[vendor] = new StoreCallException("500: try again", 500, true);
        await org.Owner.Client.PutAsync<string>("dashboard/revenue/vendor-number", new { organizationId = org.OrganizationId, connectionId = org.AppleConnectionId, vendorNumber = vendor });

        // Act
        await SyncAsync(org, "dashboard/revenue/sync");
        var failed = await TotalsAsync(org);
        _factory.Revenue.PeriodFailures.TryRemove(vendor, out _);
        await SyncAsync(org, "dashboard/revenue/sync");
        var recovered = await TotalsAsync(org);

        // Assert
        failed.Stores.Single(s => s.Store == StoreKind.Apple).Should().Match<StoreDownloadTotalDto>(s => s.Downloads == 3 && !s.Complete && s.Since == _yesterday);
        failed.Stores.Single(s => s.Store == StoreKind.Google).Downloads.Should().BeNull("nothing was read from it");
        recovered.Stores.Single(s => s.Store == StoreKind.Apple).Should().Match<StoreDownloadTotalDto>(s => s.Downloads == (_yesterday.Year == lastYear ? 100 : 103) && s.Complete);
    }
}
