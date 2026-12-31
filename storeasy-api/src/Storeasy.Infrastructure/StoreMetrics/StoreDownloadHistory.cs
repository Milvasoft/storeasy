using Microsoft.EntityFrameworkCore;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Stores;
using Storeasy.Infrastructure.Persistence.Context;

namespace Storeasy.Infrastructure.StoreMetrics;

/// <summary>
/// Keeps the downloads of closed months for good (<see cref="StoreDownloadPeriod"/>), so the all time count neither starts
/// at the first sync nor shrinks when old daily rows are deleted. The first run reads as far back as the store goes; later
/// runs add the months closed since. A failed read is a failed step of the job, never a failed job: the next run tries
/// again.
/// </summary>
/// <param name="dbContext"></param>
/// <param name="metricsGateway"></param>
/// <param name="revenueGateway"></param>
/// <param name="timeProvider"></param>
public sealed class StoreDownloadHistory(StoreasyDbContext dbContext, IStoreMetricsGateway metricsGateway, IRevenueGateway revenueGateway, TimeProvider timeProvider)
{
    // A connection that is added again reads a year that is already there month by month: what a new period covers goes first.
    private const string _replaceSql = """
        DELETE FROM "StoreDownloadPeriods" p
        USING unnest({3}::text[], {4}::date[], {5}::date[]) AS n(a, f, t)
        WHERE p."OrganizationId" = {0} AND p."Store" = {1} AND p."AppExternalId" = n.a AND p."From" <= n.t AND p."To" >= n.f;
        INSERT INTO "StoreDownloadPeriods" ("OrganizationId", "Store", "AppExternalId", "From", "To", "Downloads", "UpdatedDate")
        SELECT {0}, {1}, t.a, t.f, t.t, t.d, {2}
        FROM unnest({3}::text[], {4}::date[], {5}::date[], {6}::bigint[]) AS t(a, f, t, d);
        """;

    private readonly StoreasyDbContext _dbContext = dbContext;
    private readonly IStoreMetricsGateway _metricsGateway = metricsGateway;
    private readonly IRevenueGateway _revenueGateway = revenueGateway;
    private readonly TimeProvider _timeProvider = timeProvider;

    private sealed record Period(string AppExternalId, DateOnly From, DateOnly To, long Downloads);

    /// <summary>
    /// App Store: the yearly sales reports of the past years, then the monthly ones of this year, for every app of the
    /// account. Sets <see cref="RevenueFeed.DownloadsReadThrough"/>; the caller saves the feed.
    /// </summary>
    /// <param name="context"></param>
    /// <param name="connection">Connection with its vendor number.</param>
    /// <param name="secretJson"></param>
    /// <param name="feed"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public Task SyncAppleAsync(IStoreJobContext context, StoreConnection connection, string secretJson, RevenueFeed feed, CancellationToken cancellationToken)
        => RunAsync(context, "downloads.apple.history", connection.Name, feed.DownloadsReadThrough, async through =>
        {
            var periods = await ReadAppleAsync(secretJson, connection.VendorNumber, feed.DownloadsReadThrough, through, cancellationToken);

            await SaveAsync(context.OrganizationId, StoreKind.Apple, periods, cancellationToken);

            // Last year's report can be out before its December counts as closed: that month is already in it.
            feed.DownloadsReadThrough = periods.Select(p => p.To).Append(through).Max();

            return periods.Count;
        }, cancellationToken);

    /// <summary>
    /// Every other store: the closed months of one record, read from the store (Google Play, Microsoft Store) or summed from
    /// the daily rows. Sets <see cref="StoreMetricFeed.DownloadsReadThrough"/>; the caller saves the feed.
    /// </summary>
    /// <param name="context"></param>
    /// <param name="record"></param>
    /// <param name="feed"></param>
    /// <param name="secretJson"></param>
    /// <param name="reportBucket">Google Play: the reports bucket.</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public Task SyncRecordAsync(IStoreJobContext context, StoreApp record, StoreMetricFeed feed, string secretJson, string reportBucket, CancellationToken cancellationToken)
        => RunAsync(context, $"downloads.{record.Store.ToString().ToLowerInvariant()}.history", record.ExternalId, feed.DownloadsReadThrough, async through =>
        {
            var after = feed.DownloadsReadThrough;
            var months = record.Store switch
            {
                StoreKind.Google => await _metricsGateway.ReadPlayDownloadMonthsAsync(secretJson, reportBucket, record.ExternalId, after, through, cancellationToken),
                StoreKind.Microsoft => await _metricsGateway.ReadMicrosoftDownloadMonthsAsync(secretJson, record.ExternalId, after, through, cancellationToken),
                _ => await StoredMonthsAsync(record.Id, after, through, cancellationToken),
            };

            await SaveAsync(record.OrganizationId, record.Store, [.. months.Select(m => new Period(record.ExternalId, m.Month, m.Month.AddMonths(1).AddDays(-1), m.Downloads))], cancellationToken);

            feed.DownloadsReadThrough = through;

            return months.Count;
        }, cancellationToken);

    private async Task RunAsync(IStoreJobContext context, string stepName, string target, DateOnly? readThrough, Func<DateOnly, Task<int>> read, CancellationToken cancellationToken)
    {
        var through = StoreMetricRules.ClosedThrough(DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime));

        if (readThrough >= through)
            return;

        var step = await context.BeginStepAsync(stepName, StepDirection.Inbound, target, cancellationToken: cancellationToken);

        try
        {
            await context.EndStepAsync(step, StoreJobStepStatus.Succeeded, $"{await read(through)} periods.", cancellationToken);
        }
        catch (Exception ex) when (ex is StoreJobException or FormatException or System.Text.Json.JsonException)
        {
            await context.EndStepAsync(step, StoreJobStepStatus.Failed, ex.Message, cancellationToken);
        }
    }

    private async Task<List<Period>> ReadAppleAsync(string secretJson, string vendorNumber, DateOnly? after, DateOnly through, CancellationToken cancellationToken)
    {
        var periods = new List<Period>();
        var firstMonth = after?.AddDays(1);

        if (firstMonth == null)
        {
            var thisYear = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime).Year;
            var missing = 0;

            firstMonth = new DateOnly(thisYear, 1, 1);

            for (var year = thisYear - 1; missing < StoreMetricRules.AppleHistoryGapYears; year--)
            {
                var report = await _revenueGateway.ReadAppleSalesPeriodAsync(secretJson, vendorNumber, year, null, cancellationToken);

                if (report != null)
                {
                    periods.AddRange(Periods(report, new DateOnly(year, 1, 1), new DateOnly(year, 12, 31)));
                    missing = 0;
                    continue;
                }

                missing++;

                // Early in January last year's report is not out yet: its months are.
                if (year == thisYear - 1)
                    firstMonth = new DateOnly(year, 1, 1);
            }
        }

        for (var month = firstMonth.Value; month <= through; month = month.AddMonths(1))
        {
            var report = await _revenueGateway.ReadAppleSalesPeriodAsync(secretJson, vendorNumber, month.Year, month.Month, cancellationToken);

            if (report != null)
                periods.AddRange(Periods(report, month, month.AddMonths(1).AddDays(-1)));
        }

        return periods;
    }

    private static IEnumerable<Period> Periods(string report, DateOnly from, DateOnly to)
        => SalesReports.ParseAppleSummary(report)
                       .Where(l => l.ProductType == RevenueProductType.App && l.AppExternalId != null)
                       .GroupBy(l => l.AppExternalId, StringComparer.Ordinal)
                       .Select(g => new Period(g.Key, from, to, g.Sum(l => l.Units)));

    private async Task<List<StoreDownloadMonth>> StoredMonthsAsync(int storeAppId, DateOnly? after, DateOnly through, CancellationToken cancellationToken)
    {
        var rows = await _dbContext.StoreMetrics.Where(m => m.StoreAppId == storeAppId
                                                            && m.Country == StoreMetricRules.AllCountries
                                                            && m.Source == TrafficSource.All
                                                            && m.Downloads != null
                                                            && m.Date <= through
                                                            && (after == null || m.Date > after))
                                                .Select(m => new StoreMetricRow(m.Date, m.Country, m.Source, null, null, m.Downloads, null))
                                                .ToListAsync(cancellationToken);

        return StoreDownloadMonth.FromRows(rows);
    }

    private async Task SaveAsync(int organizationId, StoreKind store, List<Period> periods, CancellationToken cancellationToken)
    {
        if (periods.Count == 0)
            return;

        object[] parameters =
        [
            organizationId,
            (short)store,
            _timeProvider.GetUtcNow().UtcDateTime,
            periods.Select(p => p.AppExternalId).ToArray(),
            periods.Select(p => p.From).ToArray(),
            periods.Select(p => p.To).ToArray(),
            periods.Select(p => p.Downloads).ToArray(),
        ];

        await _dbContext.Database.ExecuteSqlRawAsync(_replaceSql, parameters, cancellationToken);
    }
}
