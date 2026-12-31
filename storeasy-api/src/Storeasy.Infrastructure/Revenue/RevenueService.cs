using Microsoft.EntityFrameworkCore;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.DataAccess.EfCore.Utils;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Application.Utils.Models;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Domain;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Organizations;
using Storeasy.Domain.Stores;
using Storeasy.Infrastructure.StoreMetrics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Storeasy.Infrastructure.Revenue;

/// <summary>
/// <see cref="IRevenueService"/> (docs/dashboard.md). Sales reports are read with the store connections' existing
/// credentials: the App Store daily summary sales report needs the connection's vendor number and a key with the Sales,
/// Finance or Admin role; the Play sales and earnings reports come from the reports bucket the store metrics already read.
/// The read days are replaced as a whole, so a refund or a late report row is never counted twice. Amounts stay in the
/// reports' currencies and are converted with the ECB reference rates when shown. RevenueCat metrics are kept apart and
/// never added to the store revenue.
/// </summary>
/// <param name="dayRepository"></param>
/// <param name="feedRepository"></param>
/// <param name="rateRepository"></param>
/// <param name="rateWriter"></param>
/// <param name="connectionRepository"></param>
/// <param name="storeAppRepository"></param>
/// <param name="appRepository"></param>
/// <param name="organizationRepository"></param>
/// <param name="revenueCatRepository"></param>
/// <param name="revenueCatLinkRepository"></param>
/// <param name="snapshotRepository"></param>
/// <param name="gateway"></param>
/// <param name="subscriptionReports"></param>
/// <param name="downloadHistory"></param>
/// <param name="revenueCat"></param>
/// <param name="secretProtector"></param>
/// <param name="storeJobQueue"></param>
/// <param name="auditTrail"></param>
/// <param name="options"></param>
/// <param name="timeProvider"></param>
public sealed class RevenueService(IStoreasyRepositoryBase<RevenueDay> dayRepository,
                                   IStoreasyRepositoryBase<RevenueFeed> feedRepository,
                                   IStoreasyRepositoryBase<ExchangeRate> rateRepository,
                                   ExchangeRateWriter rateWriter,
                                   IStoreasyRepositoryBase<StoreConnection> connectionRepository,
                                   IStoreasyRepositoryBase<StoreApp> storeAppRepository,
                                   IStoreasyRepositoryBase<App> appRepository,
                                   IStoreasyRepositoryBase<Organization> organizationRepository,
                                   IStoreasyRepositoryBase<RevenueCatConnection> revenueCatRepository,
                                   IStoreasyRepositoryBase<RevenueCatProjectLink> revenueCatLinkRepository,
                                   IStoreasyRepositoryBase<RevenueCatSnapshot> snapshotRepository,
                                   IRevenueGateway gateway,
                                   ISubscriptionReportService subscriptionReports,
                                   StoreDownloadHistory downloadHistory,
                                   IRevenueCatApi revenueCat,
                                   ISecretProtector secretProtector,
                                   IStoreJobQueue storeJobQueue,
                                   IAuditTrail auditTrail,
                                   RevenueOptions options,
                                   TimeProvider timeProvider) : IRevenueService
{
    private const int _maxErrorLength = 1000;

    private readonly IStoreasyRepositoryBase<RevenueDay> _dayRepository = dayRepository;
    private readonly IStoreasyRepositoryBase<RevenueFeed> _feedRepository = feedRepository;
    private readonly IStoreasyRepositoryBase<ExchangeRate> _rateRepository = rateRepository;
    private readonly ExchangeRateWriter _rateWriter = rateWriter;
    private readonly IStoreasyRepositoryBase<StoreConnection> _connectionRepository = connectionRepository;
    private readonly IStoreasyRepositoryBase<StoreApp> _storeAppRepository = storeAppRepository;
    private readonly IStoreasyRepositoryBase<App> _appRepository = appRepository;
    private readonly IStoreasyRepositoryBase<Organization> _organizationRepository = organizationRepository;
    private readonly IStoreasyRepositoryBase<RevenueCatConnection> _revenueCatRepository = revenueCatRepository;
    private readonly IStoreasyRepositoryBase<RevenueCatProjectLink> _revenueCatLinkRepository = revenueCatLinkRepository;
    private readonly IStoreasyRepositoryBase<RevenueCatSnapshot> _snapshotRepository = snapshotRepository;
    private readonly IRevenueGateway _gateway = gateway;
    private readonly ISubscriptionReportService _subscriptionReports = subscriptionReports;
    private readonly StoreDownloadHistory _downloadHistory = downloadHistory;
    private readonly IRevenueCatApi _revenueCat = revenueCat;
    private readonly ISecretProtector _secretProtector = secretProtector;
    private readonly IStoreJobQueue _storeJobQueue = storeJobQueue;
    private readonly IAuditTrail _auditTrail = auditTrail;
    private readonly RevenueOptions _options = options;
    private readonly TimeProvider _timeProvider = timeProvider;

    private sealed record ReadResult(int ConnectionId, List<RevenueDay> Rows, List<(DateOnly From, DateOnly To, bool EstimatedOnly)> Replace);

    #region Store reports

    /// <inheritdoc/>
    public async Task<RevenueSyncSummary> SyncStoresAsync(IStoreJobContext context, CancellationToken cancellationToken)
    {
        var organizationId = context.OrganizationId;
        var today = Today();
        var connections = await _connectionRepository.GetAllAsync(c => c.OrganizationId == organizationId && (c.Store == StoreKind.Apple || c.Store == StoreKind.Google),
                                                                  projection: c => new StoreConnection { Id = c.Id, Store = c.Store, Name = c.Name, VendorNumber = c.VendorNumber, ReportBucket = c.ReportBucket },
                                                                  cancellationToken: cancellationToken);
        var connectionIds = connections.Select(c => c.Id).ToList();
        var feeds = (await _feedRepository.GetAllAsync(f => f.OrganizationId == organizationId && connectionIds.Contains(f.StoreConnectionId), cancellationToken: cancellationToken))
                    .ToDictionary(f => f.StoreConnectionId);
        var records = await _storeAppRepository.GetAllAsync(s => s.OrganizationId == organizationId && s.StoreConnectionId != null && connectionIds.Contains(s.StoreConnectionId.Value),
                                                            projection: s => new StoreApp { Id = s.Id, AppId = s.AppId, StoreConnectionId = s.StoreConnectionId, ExternalId = s.ExternalId },
                                                            cancellationToken: cancellationToken);
        var knownSkus = await _dayRepository.GetAllAsync(d => d.OrganizationId == organizationId && d.ProductType == RevenueProductType.App && d.Sku != "" && d.AppExternalId != "",
                                                         projection: d => new RevenueDay { StoreConnectionId = d.StoreConnectionId, Sku = d.Sku, AppExternalId = d.AppExternalId },
                                                         cancellationToken: cancellationToken);

        await RefreshRatesAsync(context, cancellationToken);

        var results = new List<ReadResult>();
        var failed = new List<string>();
        var subscriptions = new List<(StoreConnection Connection, string SecretJson, List<StoreApp> Records)>();
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        foreach (var connection in connections)
        {
            var feed = feeds.GetValueOrDefault(connection.Id) ?? new RevenueFeed { OrganizationId = organizationId, StoreConnectionId = connection.Id, Store = connection.Store };

            feeds[connection.Id] = feed;
            feed.LastFetchedDate = now;
            feed.LastJobId = context.JobId;

            var setup = connection.Store == StoreKind.Apple ? connection.VendorNumber : connection.ReportBucket;

            if (string.IsNullOrEmpty(setup))
            {
                feed.Status = MetricFeedStatus.NeedsSetup;
                feed.LastError = connection.Store == StoreKind.Apple ? "Add the vendor number of the App Store Connect account." : "Add the Play reports bucket.";
                continue;
            }

            var step = await context.BeginStepAsync($"revenue.{connection.Store.ToString().ToLowerInvariant()}.read", StepDirection.Inbound, connection.Name, cancellationToken: cancellationToken);

            try
            {
                var opened = await context.OpenConnectionAsync(connection.Id, cancellationToken);
                var mine = records.Where(r => r.StoreConnectionId == connection.Id).ToList();
                var result = connection.Store == StoreKind.Apple
                    ? await ReadAppleAsync(organizationId, connection, opened.SecretJson, feed, mine, knownSkus.Where(k => k.StoreConnectionId == connection.Id), today, cancellationToken)
                    : await ReadPlayAsync(organizationId, connection, opened.SecretJson, feed, mine, today, cancellationToken);

                results.Add(result);
                Succeeded(feed, result.Rows, now);

                if (connection.Store == StoreKind.Apple)
                    subscriptions.Add((connection, opened.SecretJson, mine));

                await context.EndStepAsync(step, StoreJobStepStatus.Succeeded, $"{result.Rows.Count} rows.", cancellationToken);
            }
            catch (StoreCallException ex)
            {
                feed.Status = ex.StatusCode is 401 or 403 ? MetricFeedStatus.AccessDenied : feed.Status == MetricFeedStatus.Active ? MetricFeedStatus.Active : MetricFeedStatus.Failed;
                feed.LastError = Trim(ex.StatusCode is 401 or 403
                    ? connection.Store == StoreKind.Apple
                        ? $"App Store Connect refused the sales report ({ex.Message}). The API key needs the Sales, Finance or Admin role and the vendor number must be the account's."
                        : $"The service account cannot read the reports bucket ({ex.Message}). It needs \"View financial data\" in Play Console."
                    : ex.Message, RevenueFeed.ErrorMaxLength);
                failed.Add($"{connection.Name}: {feed.LastError}");
                await context.EndStepAsync(step, StoreJobStepStatus.Failed, feed.LastError, cancellationToken);
            }
            catch (FormatException ex)
            {
                feed.Status = MetricFeedStatus.Failed;
                feed.LastError = Trim($"A sales report could not be read: {ex.Message}", RevenueFeed.ErrorMaxLength);
                failed.Add($"{connection.Name}: {feed.LastError}");
                await context.EndStepAsync(step, StoreJobStepStatus.Failed, feed.LastError, cancellationToken);
            }
        }

        var written = await SaveAsync(organizationId, results, cancellationToken);

        foreach (var (connection, secretJson, mine) in subscriptions)
        {
            await _subscriptionReports.SyncAsync(context, connection, secretJson, feeds[connection.Id], mine, cancellationToken);
            await _downloadHistory.SyncAppleAsync(context, connection, secretJson, feeds[connection.Id], cancellationToken);
        }

        var newFeeds = feeds.Values.Where(f => f.Id == 0).ToList();

        await _feedRepository.AddRangeAsync(newFeeds, cancellationToken);
        await _feedRepository.UpdateAsync([.. feeds.Values.Where(f => f.Id != 0 && !newFeeds.Contains(f))], cancellationToken);

        return new RevenueSyncSummary(results.Count, written, failed);
    }

    /// <summary>
    /// The App Store days to read: the last <see cref="RevenueRules.AppleBackfillDays"/> days the first time, then from a
    /// week before the latest day read. Apple's daily reports end yesterday.
    /// </summary>
    private async Task<ReadResult> ReadAppleAsync(int organizationId,
                                                  StoreConnection connection,
                                                  string secretJson,
                                                  RevenueFeed feed,
                                                  List<StoreApp> records,
                                                  IEnumerable<RevenueDay> knownSkus,
                                                  DateOnly today,
                                                  CancellationToken cancellationToken)
    {
        var to = today.AddDays(-1);
        var from = feed.LatestDataDate?.AddDays(-RevenueRules.AppleRefreshDays) ?? today.AddDays(-RevenueRules.AppleBackfillDays);
        var lines = new List<SalesLine>();

        for (var day = from; day <= to; day = day.AddDays(1))
        {
            var text = await _gateway.ReadAppleSalesAsync(secretJson, connection.VendorNumber, day, cancellationToken);

            if (text != null)
                lines.AddRange(SalesReports.ParseAppleSummary(text));
        }

        // An in-app purchase names its app by the app's SKU: learn SKU to Apple Identifier from this read and earlier ones.
        var skus = knownSkus.GroupBy(k => k.Sku).ToDictionary(g => g.Key, g => g.First().AppExternalId, StringComparer.Ordinal);

        foreach (var line in lines.Where(l => l.ProductType == RevenueProductType.App && l.Sku != null && l.AppExternalId != null))
            skus[line.Sku] = line.AppExternalId;

        var mapped = lines.Select(l => l.AppExternalId == null && l.ParentSku != null && skus.TryGetValue(l.ParentSku, out var appleId) ? l with { AppExternalId = appleId } : l);

        return new ReadResult(connection.Id, Rows(organizationId, connection, SalesReports.Combine(mapped), records), [(from, to, false)]);
    }

    /// <summary>
    /// The Play months to read: <see cref="RevenueRules.PlayBackfillMonths"/> the first time, then this month and the last.
    /// A month with an earnings report replaces everything of the month; otherwise its estimated sales replace the month's
    /// estimated rows.
    /// </summary>
    private async Task<ReadResult> ReadPlayAsync(int organizationId, StoreConnection connection, string secretJson, RevenueFeed feed, List<StoreApp> records, DateOnly today, CancellationToken cancellationToken)
    {
        var first = new DateOnly(today.Year, today.Month, 1).AddMonths(-(feed.LatestDataDate == null ? RevenueRules.PlayBackfillMonths - 1 : 1));
        var rows = new List<RevenueDay>();
        var replace = new List<(DateOnly, DateOnly, bool)>();

        for (var month = first; month <= today; month = month.AddMonths(1))
        {
            var last = month.AddMonths(1).AddDays(-1);
            var earnings = await _gateway.ReadPlayFileAsync(secretJson, connection.ReportBucket, SalesReports.PlayEarningsFile(month), cancellationToken);

            if (earnings != null)
            {
                rows.AddRange(Rows(organizationId, connection, SalesReports.Combine(SalesReports.ParsePlayEarnings(SalesReports.ReadZip(earnings))), records));
                replace.Add((month, last, false));
                continue;
            }

            var sales = await _gateway.ReadPlayFileAsync(secretJson, connection.ReportBucket, SalesReports.PlaySalesFile(month), cancellationToken);

            if (sales == null)
                continue;

            rows.AddRange(Rows(organizationId, connection, SalesReports.Combine(SalesReports.ParsePlaySales(SalesReports.ReadZip(sales), _options.PlayEstimatedServiceFee)), records));
            replace.Add((month, last, true));
        }

        return new ReadResult(connection.Id, rows, replace);
    }

    private static List<RevenueDay> Rows(int organizationId, StoreConnection connection, IEnumerable<SalesLine> lines, List<StoreApp> records)
    {
        var byExternalId = records.Where(r => r.ExternalId != null).GroupBy(r => r.ExternalId, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        return [.. lines.Select(l =>
        {
            var record = l.AppExternalId == null ? null : byExternalId.GetValueOrDefault(l.AppExternalId);

            return new RevenueDay
            {
                OrganizationId = organizationId,
                StoreConnectionId = connection.Id,
                Store = connection.Store,
                AppId = record?.AppId,
                StoreAppId = record?.Id,
                AppExternalId = Trim(l.AppExternalId, RevenueDay.SkuMaxLength) ?? string.Empty,
                Sku = Trim(l.Sku, RevenueDay.SkuMaxLength) ?? string.Empty,
                ProductType = l.ProductType,
                Date = l.Date,
                Country = l.Country,
                Units = l.Units,
                CustomerCurrency = l.CustomerCurrency ?? string.Empty,
                CustomerAmount = l.CustomerAmount,
                ProceedsCurrency = l.ProceedsCurrency ?? string.Empty,
                ProceedsAmount = l.ProceedsAmount,
                Estimated = l.Estimated,
            };
        })];
    }

    /// <summary>
    /// Replaces the read ranges of every source with the new rows: deletes first, then adds, so a re-read day never counts
    /// twice.
    /// </summary>
    private async Task<int> SaveAsync(int organizationId, List<ReadResult> results, CancellationToken cancellationToken)
    {
        var ranges = results.SelectMany(r => r.Replace.Select(x => (r.ConnectionId, x.From, x.To, x.EstimatedOnly))).ToList();

        if (ranges.Count == 0)
            return 0;

        // One delete for every range: rows of the read connections between the first and last day, kept when outside
        // their connection's own ranges.
        var ids = ranges.Select(r => r.ConnectionId).Distinct().ToList();
        var min = ranges.Min(r => r.From);
        var max = ranges.Max(r => r.To);
        var existing = await _dayRepository.GetAllAsync(d => d.OrganizationId == organizationId && ids.Contains(d.StoreConnectionId) && d.Date >= min && d.Date <= max,
                                                        projection: d => new RevenueDay { Id = d.Id, StoreConnectionId = d.StoreConnectionId, Date = d.Date, Estimated = d.Estimated },
                                                        cancellationToken: cancellationToken);
        var remove = existing.Where(d => ranges.Any(r => r.ConnectionId == d.StoreConnectionId && d.Date >= r.From && d.Date <= r.To && (!r.EstimatedOnly || d.Estimated)))
                             .Select(d => d.Id)
                             .ToList();

        if (remove.Count > 0)
            await _dayRepository.ExecuteDeleteAsync(d => remove.Contains(d.Id), cancellationToken: cancellationToken);

        var rows = results.SelectMany(r => r.Rows).ToList();

        try
        {
            await _dayRepository.AddRangeAsync(rows, cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another read of the same days saved them first (unique key); the retry replaces them.
            throw new StoreJobException("Another revenue read saved these days at the same time; trying again.", transient: true);
        }

        return rows.Count;
    }

    private static void Succeeded(RevenueFeed feed, List<RevenueDay> rows, DateTime now)
    {
        if (rows.Count > 0)
        {
            var first = rows.Min(r => r.Date);
            var last = rows.Max(r => r.Date);

            feed.EarliestDataDate = feed.EarliestDataDate.HasValue && feed.EarliestDataDate < first ? feed.EarliestDataDate : first;
            feed.LatestDataDate = feed.LatestDataDate.HasValue && feed.LatestDataDate > last ? feed.LatestDataDate : last;
        }

        feed.Status = MetricFeedStatus.Active;
        feed.LastSucceededDate = now;
        feed.LastError = null;
    }

    /// <summary>
    /// Stores the ECB rates of the last 90 days that are not stored yet. A failure leaves the rates as they are.
    /// </summary>
    private async Task RefreshRatesAsync(IStoreJobContext context, CancellationToken cancellationToken)
    {
        var step = await context.BeginStepAsync("revenue.rates", StepDirection.Inbound, "ECB reference rates", cancellationToken: cancellationToken);

        try
        {
            var xml = await _gateway.ReadEuroRatesAsync(cancellationToken);
            var rates = xml == null ? [] : ExchangeRates.Parse(xml);
            var first = rates.Count == 0 ? DateOnly.MaxValue : rates.Min(r => r.Date);
            var stored = (await _rateRepository.GetAllAsync(r => r.Date >= first, projection: r => new ExchangeRate { Date = r.Date, Currency = r.Currency }, cancellationToken: cancellationToken))
                         .Select(r => (r.Date, r.Currency))
                         .ToHashSet();
            var missing = rates.Where(r => !stored.Contains((r.Date, r.Currency))).Select(r => new ExchangeRate { Date = r.Date, Currency = r.Currency, PerEuro = r.PerEuro }).ToList();

            var added = await _rateWriter.AddMissingAsync(missing, cancellationToken);

            await context.EndStepAsync(step, StoreJobStepStatus.Succeeded, $"{added} rates added.", cancellationToken);
        }
        catch (Exception ex) when (ex is StoreCallException or System.Xml.XmlException)
        {
            await context.EndStepAsync(step, StoreJobStepStatus.Failed, Trim(ex.Message, 300), cancellationToken);
        }
    }

    #endregion

    #region RevenueCat

    /// <inheritdoc/>
    public async Task<RevenueSyncSummary> SyncRevenueCatAsync(IStoreJobContext context, CancellationToken cancellationToken)
    {
        var organizationId = context.OrganizationId;
        var connections = await RevenueCatConnectionsAsync(organizationId, cancellationToken);

        if (connections.Count == 0)
            throw new StoreJobException("The organization has no RevenueCat key.", transient: false);

        var links = await _revenueCatLinkRepository.GetAllAsync(l => l.OrganizationId == organizationId, cancellationToken: cancellationToken);
        var today = Today();
        var appIds = links.Select(l => l.AppId).ToList();
        var from = today.AddDays(-Math.Max(7, _options.RevenueCatBackfillDays));
        var snapshots = (await _snapshotRepository.GetAllAsync(s => s.OrganizationId == organizationId && appIds.Contains(s.AppId) && s.Date >= from, cancellationToken: cancellationToken))
                        .ToDictionary(s => (s.AppId, s.Date));
        var failed = new List<string>();

        // Each connection on its own: a refused key is noted on it and on its links, and the next one is still read.
        foreach (var connection in connections)
        {
            var mine = links.Where(l => l.ConnectionId == connection.Id).ToList();
            var failures = new List<StoreCallException>();

            foreach (var link in mine)
            {
                if (await ReadProjectAsync(context, connection, link, snapshots, from, today, cancellationToken) is StoreCallException failure)
                    failures.Add(failure);
            }

            // One project that answers proves the key; its other links say themselves what is wrong with them.
            if (mine.Count > 0)
                Answered(connection, failures.Count == mine.Count ? failures[^1] : null);

            failed.AddRange(mine.Where(l => l.SyncError != null).Select(l => $"{connection.Name}, {l.ProjectName}: {l.SyncError}"));
        }

        await _snapshotRepository.AddRangeAsync([.. snapshots.Values.Where(s => s.Id == 0)], cancellationToken);
        await _snapshotRepository.UpdateAsync([.. snapshots.Values.Where(s => s.Id != 0)], cancellationToken);
        await _revenueCatLinkRepository.UpdateAsync(links, cancellationToken, l => l.SyncedDate, l => l.SyncError);
        await SaveAnswersAsync(connections, cancellationToken);

        return new RevenueSyncSummary(links.Count - failed.Count, snapshots.Count, failed);
    }

    /// <summary>
    /// Reads one linked project with its connection's key into <paramref name="snapshots"/> and notes the result on the
    /// link; returns the failure, or null.
    /// </summary>
    private async Task<StoreCallException> ReadProjectAsync(IStoreJobContext context,
                                                            RevenueCatConnection connection,
                                                            RevenueCatProjectLink link,
                                                            Dictionary<(int, DateOnly), RevenueCatSnapshot> snapshots,
                                                            DateOnly from,
                                                            DateOnly today,
                                                            CancellationToken cancellationToken)
    {
        var step = await context.BeginStepAsync("revenuecat.read", StepDirection.Inbound, link.ProjectName, cancellationToken: cancellationToken);

        try
        {
            var key = OpenKey(connection);
            var overview = await _revenueCat.GetOverviewAsync(key, link.ProjectId, _options.RevenueCatCurrency, cancellationToken);
            var currency = overview.Currency ?? _options.RevenueCatCurrency;
            var start = link.SyncedDate == null ? from : today.AddDays(-7);
            var daily = await _revenueCat.GetDailyRevenueAsync(key, link.ProjectId, currency, start, today, cancellationToken);

            foreach (var (day, revenue) in daily)
                Snapshot(snapshots, link.OrganizationId, link.AppId, day, currency).Revenue = revenue;

            var current = Snapshot(snapshots, link.OrganizationId, link.AppId, today, currency);

            current.HasOverview = true;
            current.Metrics = overview.Metrics;
            current.Mrr = RevenueCatResponses.Value(overview.Metrics, RevenueCatResponses.Mrr);
            current.Revenue28Days = RevenueCatResponses.Value(overview.Metrics, RevenueCatResponses.Revenue);
            current.ActiveSubscriptions = (long?)RevenueCatResponses.Value(overview.Metrics, RevenueCatResponses.ActiveSubscriptions);
            current.ActiveTrials = (long?)RevenueCatResponses.Value(overview.Metrics, RevenueCatResponses.ActiveTrials);
            current.NewCustomers = (long?)RevenueCatResponses.Value(overview.Metrics, RevenueCatResponses.NewCustomers);
            link.SyncedDate = _timeProvider.GetUtcNow().UtcDateTime;
            link.SyncError = null;
            await context.EndStepAsync(step, StoreJobStepStatus.Succeeded, $"{daily.Count} days, {overview.Metrics.Count} metrics.", cancellationToken);

            return null;
        }
        catch (StoreCallException ex)
        {
            link.SyncError = Trim(ex.StatusCode is 401 or 403 ? $"RevenueCat refused the key for this project ({ex.Message}). It needs charts_metrics read permissions." : ex.Message, 500);
            await context.EndStepAsync(step, StoreJobStepStatus.Failed, link.SyncError, cancellationToken);

            return ex;
        }
    }

    /// <summary>
    /// Notes on the connection what RevenueCat answered to its key.
    /// </summary>
    private void Answered(RevenueCatConnection connection, StoreCallException failure)
    {
        connection.Status = failure == null ? ConnectionStatus.Verified : failure.StatusCode is 401 or 403 ? ConnectionStatus.Rejected : ConnectionStatus.Unreachable;
        connection.LastVerifyError = Trim(failure?.Message, RevenueCatConnection.ErrorMaxLength);

        if (failure == null)
            connection.LastVerifiedDate = _timeProvider.GetUtcNow().UtcDateTime;
    }

    /// <summary>
    /// Saves what RevenueCat answered to each key, and only that: the key itself may have been replaced in the meantime. A
    /// connection removed in the meantime has nothing left to note.
    /// </summary>
    private async Task SaveAnswersAsync(List<RevenueCatConnection> connections, CancellationToken cancellationToken)
    {
        try
        {
            await _revenueCatRepository.UpdateAsync(connections, cancellationToken, c => c.Status, c => c.LastVerifiedDate, c => c.LastVerifyError);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Removed while its projects were read.
        }
    }

    private static RevenueCatSnapshot Snapshot(Dictionary<(int, DateOnly), RevenueCatSnapshot> snapshots, int organizationId, int appId, DateOnly day, string currency)
    {
        if (!snapshots.TryGetValue((appId, day), out var snapshot))
        {
            snapshot = new RevenueCatSnapshot { OrganizationId = organizationId, AppId = appId, Date = day };
            snapshots[(appId, day)] = snapshot;
        }

        snapshot.Currency = currency;

        return snapshot;
    }

    /// <inheritdoc/>
    public async Task<Response<RevenueCatConnectionDto>> SaveRevenueCatAsync(int organizationId, int? connectionId, string name, string key, CancellationToken cancellationToken)
    {
        name = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        key = string.IsNullOrWhiteSpace(key) ? null : key.Trim();

        var connections = await RevenueCatConnectionsAsync(organizationId, cancellationToken);
        var connection = connectionId == null ? new RevenueCatConnection { OrganizationId = organizationId } : connections.Find(c => c.Id == connectionId);

        if (connection == null)
            return Response<RevenueCatConnectionDto>.Error(null, MessageKey.RevenueCatConnectionNotFound);

        if (key == null && connectionId == null)
            return Response<RevenueCatConnectionDto>.Error(null, MessageKey.RevenueCatKeyInvalid);

        if (name != null && connections.Exists(c => c.Id != connection.Id && string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
            return Response<RevenueCatConnectionDto>.Error(null, MessageKey.RevenueCatNameTaken);

        if (key != null)
        {
            // A key saved before several were possible has no hash yet: it is opened once to get one.
            foreach (var unhashed in connections.Where(c => c.KeyHash == null))
                unhashed.KeyHash = TryOpenKey(unhashed) is string opened ? KeyHash(organizationId, opened) : null;

            var hash = KeyHash(organizationId, key);

            if (connections.Exists(c => c.Id != connection.Id && c.KeyHash == hash))
                return Response<RevenueCatConnectionDto>.Error(null, MessageKey.RevenueCatKeyExists);

            List<RevenueCatProject> projects;

            try
            {
                projects = await _revenueCat.ListProjectsAsync(key, cancellationToken);
            }
            catch (StoreCallException ex)
            {
                return Response<RevenueCatConnectionDto>.Error(null, ex.Transient ? MessageKey.RevenueCatUnreachable : MessageKey.RevenueCatKeyRejected);
            }

            var sealedSecret = _secretProtector.Protect(Encoding.UTF8.GetBytes(key), Context(organizationId));

            connection.EncryptedSecret = sealedSecret.EncryptedSecret;
            connection.EncryptedDataKey = sealedSecret.EncryptedDataKey;
            connection.KeyVersion = sealedSecret.KeyVersion;
            connection.KeyHash = hash;
            connection.Fingerprint = Trim($"****{(key.Length > 8 ? key[^4..] : string.Empty)} ({projects.Count} projects)", RevenueCatConnection.FingerprintMaxLength);
            Answered(connection, null);
            name ??= connection.Name ?? FreeName(connections, projects.Count == 1 ? projects[0].Name : null);
        }

        connection.Name = name ?? connection.Name;

        try
        {
            if (connection.Id == 0)
                await _revenueCatRepository.AddAsync(connection, cancellationToken);
            else
                await _revenueCatRepository.UpdateAsync(connection, cancellationToken);

            var hashed = connections.Where(c => c.Id != connection.Id && c.KeyHash != null).ToList();

            if (key != null && hashed.Count > 0)
                await _revenueCatRepository.UpdateAsync(hashed, cancellationToken, c => c.KeyHash);
        }
        catch (DbUpdateException)
        {
            // The same key or name was saved at the same moment (unique keys).
            return Response<RevenueCatConnectionDto>.Error(null, key == null ? MessageKey.RevenueCatNameTaken : MessageKey.RevenueCatKeyExists);
        }

        await _auditTrail.WriteAsync(organizationId,
                                     AuditAction.RevenueCatConnectionSaved,
                                     connection.Id.ToString(CultureInfo.InvariantCulture),
                                     key == null ? $"RevenueCat key renamed to '{connection.Name}'." : $"RevenueCat key '{connection.Name}' saved ({connection.Fingerprint}).",
                                     details: new { connection.Name, connection.Fingerprint },
                                     cancellationToken: cancellationToken);

        return Response<RevenueCatConnectionDto>.Success(ConnectionDto(connection));
    }

    /// <inheritdoc/>
    public async Task<Response<int>> RemoveRevenueCatAsync(int organizationId, int? connectionId, CancellationToken cancellationToken)
    {
        var connections = await _revenueCatRepository.GetAllAsync(c => c.OrganizationId == organizationId, projection: c => new RevenueCatConnection { Id = c.Id, Name = c.Name }, cancellationToken: cancellationToken);

        if (connections.Count == 0)
            return Response<int>.Error(0, MessageKey.RevenueCatConnectionMissing);

        // Without an id only a single key is unambiguous.
        if (connectionId == null && connections.Count > 1)
            return Response<int>.Error(0, MessageKey.RevenueCatConnectionRequired);

        var connection = connections.FirstOrDefault(c => connectionId == null || c.Id == connectionId);

        if (connection == null)
            return Response<int>.Error(0, MessageKey.RevenueCatConnectionNotFound);

        var removed = await _revenueCatRepository.ExecuteDeleteAsync(c => c.Id == connection.Id && c.OrganizationId == organizationId, cancellationToken: cancellationToken);

        await _revenueCatLinkRepository.ExecuteDeleteAsync(l => l.ConnectionId == connection.Id && l.OrganizationId == organizationId, cancellationToken: cancellationToken);
        await _auditTrail.WriteAsync(organizationId, AuditAction.RevenueCatConnectionRemoved, connection.Id.ToString(CultureInfo.InvariantCulture), $"RevenueCat key '{connection.Name}' removed.", details: new { connection.Name }, cancellationToken: cancellationToken);

        return Response<int>.Success(removed);
    }

    /// <inheritdoc/>
    public async Task<Response<List<RevenueCatProjectDto>>> ListRevenueCatProjectsAsync(int organizationId, int? connectionId, CancellationToken cancellationToken)
    {
        var connections = await RevenueCatConnectionsAsync(organizationId, cancellationToken);

        if (connections.Count == 0)
            return Response<List<RevenueCatProjectDto>>.Error(null, MessageKey.RevenueCatConnectionMissing);

        var asked = connections.Where(c => connectionId == null || c.Id == connectionId).ToList();

        if (asked.Count == 0)
            return Response<List<RevenueCatProjectDto>>.Error(null, MessageKey.RevenueCatConnectionNotFound);

        var links = await _revenueCatLinkRepository.GetAllAsync(l => l.OrganizationId == organizationId, cancellationToken: cancellationToken);
        var projects = new List<RevenueCatProjectDto>();
        var failures = new List<StoreCallException>();

        // A refused key leaves out its own projects only; its state on the revenue sources says why.
        foreach (var connection in asked)
        {
            try
            {
                var listed = await _revenueCat.ListProjectsAsync(OpenKey(connection), cancellationToken);

                Answered(connection, null);
                projects.AddRange(listed.Select(p =>
                {
                    var link = links.FirstOrDefault(l => l.ConnectionId == connection.Id && l.ProjectId == p.Id);

                    return new RevenueCatProjectDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        AppId = link?.AppId,
                        ConnectionId = connection.Id,
                        ConnectionName = connection.Name,
                        SyncedDate = link?.SyncedDate,
                        SyncError = link?.SyncError,
                    };
                }));
            }
            catch (StoreCallException ex)
            {
                Answered(connection, ex);
                failures.Add(ex);
            }
        }

        await SaveAnswersAsync(asked, cancellationToken);

        return failures.Count == asked.Count
            ? Response<List<RevenueCatProjectDto>>.Error(null, failures.Exists(f => f.Transient) ? MessageKey.RevenueCatUnreachable : MessageKey.RevenueCatKeyRejected)
            : Response<List<RevenueCatProjectDto>>.Success(projects);
    }

    /// <inheritdoc/>
    public async Task<Response<RevenueCatProjectDto>> LinkRevenueCatProjectAsync(int organizationId, int appId, string projectId, int? connectionId, CancellationToken cancellationToken)
    {
        var app = await _appRepository.GetFirstOrDefaultAsync(a => a.Id == appId && a.OrganizationId == organizationId, projection: a => new App { Id = a.Id, Name = a.Name }, cancellationToken: cancellationToken);

        if (app == null)
            return Response<RevenueCatProjectDto>.Error(null, MessageKey.AppNotFound);

        if (string.IsNullOrWhiteSpace(projectId))
        {
            await _revenueCatLinkRepository.ExecuteDeleteAsync(l => l.AppId == appId && l.OrganizationId == organizationId, cancellationToken: cancellationToken);
            await _auditTrail.WriteAsync(organizationId, AuditAction.RevenueCatProjectLinked, appId.ToString(CultureInfo.InvariantCulture), $"{app.Name} unlinked from RevenueCat.", cancellationToken: cancellationToken);

            return Response<RevenueCatProjectDto>.Success(null);
        }

        // Without a connection the project is looked for behind every key.
        var projects = await ListRevenueCatProjectsAsync(organizationId, connectionId, cancellationToken);

        if (!projects.IsSuccess)
            return Response<RevenueCatProjectDto>.Error(null, projects.Messages?.FirstOrDefault()?.Key ?? MessageKey.RevenueCatKeyRejected);

        var project = projects.Data.FirstOrDefault(p => p.Id == projectId.Trim());

        if (project == null)
            return Response<RevenueCatProjectDto>.Error(null, MessageKey.RevenueCatProjectNotFound);

        var link = await _revenueCatLinkRepository.GetFirstOrDefaultAsync(l => l.AppId == appId && l.OrganizationId == organizationId, cancellationToken: cancellationToken)
                   ?? new RevenueCatProjectLink { OrganizationId = organizationId, AppId = appId };

        // Another project starts its own history: its first read goes back again.
        if (link.ProjectId != project.Id)
            link.SyncedDate = null;

        link.ConnectionId = project.ConnectionId;
        link.SyncError = null;
        link.ProjectId = project.Id;
        link.ProjectName = Trim(project.Name, RevenueCatProjectLink.ShortMaxLength);

        if (link.Id == 0)
            await _revenueCatLinkRepository.AddAsync(link, cancellationToken);
        else
            await _revenueCatLinkRepository.UpdateAsync(link, cancellationToken);

        await _auditTrail.WriteAsync(organizationId, AuditAction.RevenueCatProjectLinked, appId.ToString(CultureInfo.InvariantCulture), $"{app.Name} linked to the RevenueCat project {project.Name} ({project.ConnectionName}).", details: new { project.Id, project.Name, project.ConnectionId }, cancellationToken: cancellationToken);
        await _storeJobQueue.EnqueueAsync([new StoreJobRequest(organizationId, StoreJobKind.SyncRevenueCat, null)], cancellationToken);

        return Response<RevenueCatProjectDto>.Success(new RevenueCatProjectDto { Id = project.Id, Name = project.Name, AppId = appId, ConnectionId = project.ConnectionId, ConnectionName = project.ConnectionName });
    }

    #endregion

    #region Settings and queue

    /// <inheritdoc/>
    public async Task<Response<List<long>>> QueueAsync(int organizationId, CancellationToken cancellationToken)
    {
        var revenueCat = await _revenueCatRepository.GetFirstOrDefaultAsync(c => c.OrganizationId == organizationId, projection: c => (int?)c.Id, cancellationToken: cancellationToken);
        var requests = new List<StoreJobRequest> { new(organizationId, StoreJobKind.SyncRevenue, null) };

        if (revenueCat.HasValue)
            requests.Add(new StoreJobRequest(organizationId, StoreJobKind.SyncRevenueCat, null));

        return Response<List<long>>.Success([.. await _storeJobQueue.EnqueueAsync(requests, cancellationToken)]);
    }

    /// <inheritdoc/>
    public async Task<int> QueueScheduledAsync(CancellationToken cancellationToken)
    {
        var stores = (await _connectionRepository.GetAllAsync(c => (c.Store == StoreKind.Apple && c.VendorNumber != null) || (c.Store == StoreKind.Google && c.ReportBucket != null),
                                                              projection: c => new StoreConnection { OrganizationId = c.OrganizationId },
                                                              cancellationToken: cancellationToken))
                     .Select(c => c.OrganizationId).Distinct().ToList();
        var revenueCat = (await _revenueCatLinkRepository.GetAllAsync(l => true, projection: l => new RevenueCatProjectLink { OrganizationId = l.OrganizationId }, cancellationToken: cancellationToken))
                         .Select(l => l.OrganizationId).Distinct().ToList();
        var requests = stores.Select(o => new StoreJobRequest(o, StoreJobKind.SyncRevenue, null))
                             .Concat(revenueCat.Select(o => new StoreJobRequest(o, StoreJobKind.SyncRevenueCat, null)))
                             .ToList();

        if (requests.Count > 0)
            await _storeJobQueue.EnqueueAsync(requests, cancellationToken);

        return requests.Count;
    }

    /// <inheritdoc/>
    public async Task<Response<RevenueSourcesDto>> GetSourcesAsync(int organizationId, CancellationToken cancellationToken)
    {
        var connections = await _connectionRepository.GetAllAsync(c => c.OrganizationId == organizationId,
                                                                  projection: c => new StoreConnection { Id = c.Id, Store = c.Store, Name = c.Name, VendorNumber = c.VendorNumber, ReportBucket = c.ReportBucket },
                                                                  cancellationToken: cancellationToken);
        var feeds = (await _feedRepository.GetAllAsync(f => f.OrganizationId == organizationId, cancellationToken: cancellationToken)).ToDictionary(f => f.StoreConnectionId);
        var currency = await _organizationRepository.GetFirstOrDefaultAsync(o => o.Id == organizationId, projection: o => o.ReportingCurrency, cancellationToken: cancellationToken);
        var revenueCat = (await RevenueCatConnectionsAsync(organizationId, cancellationToken)).Select(ConnectionDto).ToList();
        var links = await _revenueCatLinkRepository.GetAllAsync(l => l.OrganizationId == organizationId,
                                                                projection: l => new RevenueCatProjectLink { AppId = l.AppId, ConnectionId = l.ConnectionId, ProjectId = l.ProjectId, ProjectName = l.ProjectName, SyncedDate = l.SyncedDate, SyncError = l.SyncError },
                                                                cancellationToken: cancellationToken);
        var ratesDate = (await _rateRepository.GetAllAsync(r => r.Currency == "USD", projection: r => new ExchangeRate { Date = r.Date }, cancellationToken: cancellationToken))
                        .Select(r => (DateOnly?)r.Date).DefaultIfEmpty(null).Max();

        return Response<RevenueSourcesDto>.Success(new RevenueSourcesDto
        {
            ReportingCurrency = currency ?? "USD",
            ReportingCurrencies = [.. ExchangeRates.ReportingCurrencies],
            Feeds = [.. connections.OrderBy(c => c.Store).ThenBy(c => c.Name).Select(c =>
            {
                var feed = feeds.GetValueOrDefault(c.Id);
                var supported = c.Store is StoreKind.Apple or StoreKind.Google;

                return new RevenueFeedDto
                {
                    ConnectionId = c.Id,
                    ConnectionName = c.Name,
                    Store = c.Store,
                    Status = feed?.Status ?? (supported ? MetricFeedStatus.NeedsSetup : MetricFeedStatus.NotEnabled),
                    VendorNumber = c.VendorNumber,
                    ReportBucket = c.ReportBucket,
                    LastSucceededDate = feed?.LastSucceededDate,
                    LatestDataDate = feed?.LatestDataDate,
                    LastError = feed?.LastError,
                    SubscriptionLatestDate = feed?.SubscriptionLatestDate,
                    SubscriptionError = feed?.SubscriptionError,
                    Supported = supported,
                };
            })],
            RevenueCat = revenueCat.OrderBy(c => c.Id).FirstOrDefault(),
            RevenueCatConnections = revenueCat,
            RevenueCatLinks = [.. links.Select(l => new RevenueCatProjectDto
            {
                Id = l.ProjectId,
                Name = l.ProjectName,
                AppId = l.AppId,
                ConnectionId = l.ConnectionId,
                ConnectionName = revenueCat.Find(c => c.Id == l.ConnectionId)?.Name,
                SyncedDate = l.SyncedDate,
                SyncError = l.SyncError,
            })],
            RatesDate = ratesDate,
        });
    }

    /// <inheritdoc/>
    public async Task<Response<string>> SetVendorNumberAsync(int organizationId, int connectionId, string vendorNumber, CancellationToken cancellationToken)
    {
        var connection = await _connectionRepository.GetFirstOrDefaultAsync(c => c.Id == connectionId && c.OrganizationId == organizationId,
                                                                            projection: c => new StoreConnection { Id = c.Id, Store = c.Store, Name = c.Name, VendorNumber = c.VendorNumber },
                                                                            cancellationToken: cancellationToken);

        if (connection == null)
            return Response<string>.Error(null, MessageKey.StoreConnectionNotFound);

        if (connection.Store != StoreKind.Apple)
            return Response<string>.Error(null, MessageKey.VendorNumberAppleOnly);

        var normalized = RevenueRules.NormalizeVendorNumber(vendorNumber);

        if (normalized == null)
            return Response<string>.Error(null, MessageKey.VendorNumberInvalid);

        var stored = normalized.Length == 0 ? null : normalized;

        if (stored == connection.VendorNumber)
            return Response<string>.Success(stored);

        await _connectionRepository.ExecuteUpdateAsync(c => c.Id == connection.Id && c.OrganizationId == organizationId, new SetPropertyBuilder<StoreConnection>().SetPropertyValue(c => c.VendorNumber, stored), cancellationToken);

        // Another account: its download history has to be read from the start.
        await _feedRepository.ExecuteUpdateAsync(f => f.StoreConnectionId == connection.Id && f.OrganizationId == organizationId, new SetPropertyBuilder<RevenueFeed>().SetPropertyValue(f => f.DownloadsReadThrough, null), cancellationToken);
        await _auditTrail.WriteAsync(organizationId,
                                     AuditAction.VendorNumberUpdated,
                                     connection.Id.ToString(CultureInfo.InvariantCulture),
                                     $"App Store Connect connection '{connection.Name}' vendor number {(stored == null ? "cleared" : $"set to {stored}")}.",
                                     StoreKind.Apple,
                                     new { VendorNumber = stored, Previous = connection.VendorNumber },
                                     cancellationToken);

        if (stored != null)
            await _storeJobQueue.EnqueueAsync([new StoreJobRequest(organizationId, StoreJobKind.SyncRevenue, null)], cancellationToken);

        return Response<string>.Success(stored);
    }

    /// <inheritdoc/>
    public async Task<Response<string>> SetReportingCurrencyAsync(int organizationId, string currency, CancellationToken cancellationToken)
    {
        currency = currency?.Trim().ToUpperInvariant();

        if (!RevenueRules.IsReportingCurrency(currency))
            return Response<string>.Error(null, MessageKey.ReportingCurrencyInvalid);

        await _organizationRepository.ExecuteUpdateAsync(o => o.Id == organizationId, new SetPropertyBuilder<Organization>().SetPropertyValue(o => o.ReportingCurrency, currency), cancellationToken);
        await _auditTrail.WriteAsync(organizationId, AuditAction.ReportingCurrencyUpdated, organizationId.ToString(CultureInfo.InvariantCulture), $"Reporting currency set to {currency}.", details: new { currency }, cancellationToken: cancellationToken);

        return Response<string>.Success(currency);
    }

    #endregion

    #region Report

    /// <inheritdoc/>
    public async Task<Response<RevenueReportDto>> GetRevenueAsync(RevenueFilter filter, CancellationToken cancellationToken)
    {
        var organizationId = filter.OrganizationId;
        var (from, to, previousFrom, previousTo) = RevenueRules.Period(Today(), filter.From, filter.To, filter.Days);
        var currency = await _organizationRepository.GetFirstOrDefaultAsync(o => o.Id == organizationId, projection: o => o.ReportingCurrency, cancellationToken: cancellationToken) ?? "USD";
        var country = filter.Country?.Trim().ToUpperInvariant();
        var rows = await _dayRepository.GetAllAsync(d => d.OrganizationId == organizationId
                                                         && d.Date >= previousFrom && d.Date <= to
                                                         && (filter.AppId == null || d.AppId == filter.AppId)
                                                         && (filter.Store == null || d.Store == filter.Store)
                                                         && (country == null || d.Country == country)
                                                         && (filter.ProductType == null || d.ProductType == filter.ProductType),
                                                    projection: d => new RevenueDay
                                                    {
                                                        AppId = d.AppId,
                                                        Store = d.Store,
                                                        ProductType = d.ProductType,
                                                        Date = d.Date,
                                                        Country = d.Country,
                                                        Units = d.Units,
                                                        CustomerCurrency = d.CustomerCurrency,
                                                        CustomerAmount = d.CustomerAmount,
                                                        ProceedsCurrency = d.ProceedsCurrency,
                                                        ProceedsAmount = d.ProceedsAmount,
                                                        Estimated = d.Estimated,
                                                    },
                                                    cancellationToken: cancellationToken);
        var rates = await RatesAsync(previousFrom, to, cancellationToken);
        var names = (await _appRepository.GetAllAsync(a => a.OrganizationId == organizationId, projection: a => new App { Id = a.Id, Name = a.Name }, cancellationToken: cancellationToken))
                    .ToDictionary(a => a.Id, a => a.Name);
        var report = RevenueReports.Build(rows, rates, currency, from, to, previousFrom, previousTo, names);

        var figures = await RevenueCatFiguresAsync(organizationId, filter.AppId == null ? null : [filter.AppId.Value], from, to, currency, rates, cancellationToken);

        report.RevenueCatByApp = figures;
        report.RevenueCat = figures.Count > 0 ? RevenueReports.Sum(figures.Values) : null;

        // The subscription reports are App Store only and are not split by country here: a filter they cannot answer leaves them out.
        if (country == null && (filter.Store is null or StoreKind.Apple) && (filter.ProductType is null or RevenueProductType.Subscription))
            (report.Subscriptions, report.SubscriptionsByApp) = await _subscriptionReports.GetFiguresAsync(organizationId, filter.AppId, from, to, currency, rates, cancellationToken);

        return Response<RevenueReportDto>.Success(report);
    }

    /// <summary>
    /// The ECB rates of a period, with the days before it the conversion may look back to.
    /// </summary>
    public async Task<ExchangeRates> RatesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var start = from.AddDays(-ExchangeRates.LookBackDays);
        var latest = (await _rateRepository.GetAllAsync(r => r.Date <= to && r.Date >= start,
                                                        projection: r => new ExchangeRate { Date = r.Date, Currency = r.Currency, PerEuro = r.PerEuro },
                                                        cancellationToken: cancellationToken)).ToList();

        // A period after the stored rates (the sync has not run yet) uses the latest rates.
        if (latest.Count == 0 || latest.Max(r => r.Date) < to.AddDays(-ExchangeRates.LookBackDays))
        {
            var last = (await _rateRepository.GetAllAsync(r => r.Currency == "USD", projection: r => new ExchangeRate { Date = r.Date }, cancellationToken: cancellationToken))
                       .Select(r => (DateOnly?)r.Date).DefaultIfEmpty(null).Max();

            if (last is DateOnly day)
            {
                var recent = await _rateRepository.GetAllAsync(r => r.Date == day, projection: r => new ExchangeRate { Date = r.Date, Currency = r.Currency, PerEuro = r.PerEuro }, cancellationToken: cancellationToken);

                latest.AddRange(recent.Select(r => new ExchangeRate { Date = to, Currency = r.Currency, PerEuro = r.PerEuro }));
            }
        }

        return new ExchangeRates(latest.Select(r => new EuroRate(r.Date, r.Currency, r.PerEuro)));
    }

    /// <summary>
    /// RevenueCat figures per linked app of the organization (or of <paramref name="appIds"/>), in the reporting currency.
    /// </summary>
    public async Task<Dictionary<int, RevenueCatFiguresDto>> RevenueCatFiguresAsync(int organizationId, List<int> appIds, DateOnly from, DateOnly to, string currency, ExchangeRates rates, CancellationToken cancellationToken)
    {
        var snapshots = await _snapshotRepository.GetAllAsync(s => s.OrganizationId == organizationId && (appIds == null || appIds.Contains(s.AppId)) && s.Date <= to.AddDays(1) && s.Date >= from.AddDays(-30),
                                                              projection: s => new RevenueCatSnapshot
                                                              {
                                                                  AppId = s.AppId,
                                                                  Date = s.Date,
                                                                  Currency = s.Currency,
                                                                  Revenue = s.Revenue,
                                                                  HasOverview = s.HasOverview,
                                                                  Mrr = s.Mrr,
                                                                  Revenue28Days = s.Revenue28Days,
                                                                  ActiveSubscriptions = s.ActiveSubscriptions,
                                                                  ActiveTrials = s.ActiveTrials,
                                                                  NewCustomers = s.NewCustomers,
                                                              },
                                                              cancellationToken: cancellationToken);

        return RevenueReports.RevenueCat(snapshots, rates, currency, from, to);
    }

    #endregion

    /// <summary>
    /// The organization's RevenueCat connections with their sealed keys, by name.
    /// </summary>
    private async Task<List<RevenueCatConnection>> RevenueCatConnectionsAsync(int organizationId, CancellationToken cancellationToken)
        => [.. (await _revenueCatRepository.GetAllAsync(c => c.OrganizationId == organizationId, cancellationToken: cancellationToken)).OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ThenBy(c => c.Id)];

    /// <summary>
    /// The key of a connection. One this server cannot open is reported like a refused key, so the other connections go on.
    /// </summary>
    private string OpenKey(RevenueCatConnection connection)
        => TryOpenKey(connection) ?? throw new StoreCallException("The saved key cannot be opened with this server's encryption key. Save the RevenueCat key again.", 401, false);

    private string TryOpenKey(RevenueCatConnection connection)
    {
        try
        {
            return Encoding.UTF8.GetString(_secretProtector.Unprotect(new ProtectedSecret(connection.EncryptedSecret, connection.EncryptedDataKey, connection.KeyVersion), Context(connection.OrganizationId)));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static string KeyHash(int organizationId, string key) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{Context(organizationId)}:{key}")));

    /// <summary>
    /// A name for a key saved without one: its only project's name, or "RevenueCat", with a number when taken.
    /// </summary>
    private static string FreeName(List<RevenueCatConnection> connections, string projectName)
    {
        var wanted = string.IsNullOrWhiteSpace(projectName) ? "RevenueCat" : Trim(projectName.Trim(), RevenueCatConnection.NameMaxLength - 5);
        var name = wanted;

        for (var number = 2; connections.Exists(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)); number++)
            name = $"{wanted} {number}";

        return name;
    }

    private static string Context(int organizationId) => string.Create(CultureInfo.InvariantCulture, $"RevenueCatConnection:{organizationId}");

    private static RevenueCatConnectionDto ConnectionDto(RevenueCatConnection connection) => new()
    {
        Id = connection.Id,
        Name = connection.Name,
        Fingerprint = connection.Fingerprint,
        Status = connection.Status,
        LastVerifiedDate = connection.LastVerifiedDate,
        LastVerifyError = connection.LastVerifyError,
    };

    private DateOnly Today() => DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

    private static string Trim(string value, int max) => value == null || value.Length <= max ? value : value[..max];
}
