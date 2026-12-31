using Microsoft.EntityFrameworkCore;
using Storeasy.Application.Dtos.StoreMetricDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Stores;
using Storeasy.Infrastructure.Persistence.Context;

namespace Storeasy.Infrastructure.StoreMetrics;

/// <summary>
/// <see cref="IDownloadTotalsQuery"/> over the database. For a store record it adds up the closed periods and the daily rows
/// after the last of them, so no day counts twice. The App Store's days come from the sales reports like its periods; an
/// account without them falls back to the analytics rows, which start when the reports were enabled. Removed apps are left
/// out, and hidden ones unless they were downloaded.
/// </summary>
/// <param name="dbContext"></param>
public sealed class DownloadTotalsQuery(StoreasyDbContext dbContext) : IDownloadTotalsQuery
{
    private readonly StoreasyDbContext _dbContext = dbContext;

    private sealed record Part(long Downloads, DateOnly Since);

    /// <inheritdoc/>
    public async Task<DownloadTotalsDto> GetAsync(int organizationId, int? appId, CancellationToken cancellationToken)
    {
        var apps = await _dbContext.Apps.Where(a => a.OrganizationId == organizationId && !a.IsDeleted && (appId == null || a.Id == appId))
                                        .Select(a => new { a.Id, a.Name, Hidden = a.HiddenDate != null })
                                        .ToListAsync(cancellationToken);
        var records = await _dbContext.StoreApps.Where(s => s.OrganizationId == organizationId && !s.App.IsDeleted && (appId == null || s.AppId == appId))
                                                .Select(s => new { s.Id, s.AppId, s.Store, s.ExternalId, s.StoreConnectionId })
                                                .ToListAsync(cancellationToken);
        var periods = (await _dbContext.StoreDownloadPeriods.Where(p => p.OrganizationId == organizationId)
                                                            .GroupBy(p => new { p.Store, p.AppExternalId })
                                                            .Select(g => new { g.Key.Store, g.Key.AppExternalId, Downloads = g.Sum(p => p.Downloads), Since = g.Min(p => p.From) })
                                                            .ToListAsync(cancellationToken)).ToDictionary(p => (p.Store, p.AppExternalId), p => new Part(p.Downloads, p.Since));
        var days = (await _dbContext.StoreMetrics.Where(m => m.OrganizationId == organizationId
                                                             && m.Country == StoreMetricRules.AllCountries
                                                             && m.Source == TrafficSource.All
                                                             && m.Downloads != null
                                                             && !_dbContext.StoreDownloadPeriods.Any(p => p.OrganizationId == organizationId && p.Store == m.Store && p.AppExternalId == m.StoreApp.ExternalId && p.To >= m.Date))
                                                 .GroupBy(m => m.StoreAppId)
                                                 .Select(g => new { g.Key, Downloads = g.Sum(m => m.Downloads.Value), Since = g.Min(m => m.Date) })
                                                 .ToListAsync(cancellationToken)).ToDictionary(d => d.Key, d => new Part(d.Downloads, d.Since));
        var sales = (await _dbContext.RevenueDays.Where(d => d.OrganizationId == organizationId
                                                             && d.Store == StoreKind.Apple
                                                             && d.ProductType == RevenueProductType.App
                                                             && !_dbContext.StoreDownloadPeriods.Any(p => p.OrganizationId == organizationId && p.Store == StoreKind.Apple && p.AppExternalId == d.AppExternalId && p.To >= d.Date))
                                                 .GroupBy(d => d.AppExternalId)
                                                 .Select(g => new { g.Key, Downloads = g.Sum(d => d.Units), Since = g.Min(d => d.Date) })
                                                 .ToListAsync(cancellationToken)).ToDictionary(d => d.Key, d => new Part(d.Downloads, d.Since));
        var salesFeeds = await _dbContext.RevenueFeeds.Where(f => f.OrganizationId == organizationId && f.Store == StoreKind.Apple)
                                                      .Select(f => new { f.StoreConnectionId, HasSales = f.LastSucceededDate != null, Complete = f.DownloadsReadThrough != null })
                                                      .ToDictionaryAsync(f => f.StoreConnectionId, cancellationToken);
        var completeRecords = (await _dbContext.StoreMetricFeeds.Where(f => f.OrganizationId == organizationId && f.DownloadsReadThrough != null).Select(f => f.StoreAppId).ToListAsync(cancellationToken)).ToHashSet();
        var ownStore = (await _dbContext.StorefrontDownloadDays.Where(d => d.OrganizationId == organizationId && (appId == null || d.AppId == appId))
                                                               .GroupBy(d => d.AppId)
                                                               .Select(g => new { g.Key, Downloads = g.Sum(d => d.Downloads), Since = g.Min(d => d.Date) })
                                                               .ToListAsync(cancellationToken)).ToDictionary(d => d.Key, d => new Part(d.Downloads, d.Since));

        var stores = new List<(int AppId, StoreDownloadTotalDto Total)>();

        foreach (var record in records.Where(r => StoreChannels.HasMetrics(r.Store)))
        {
            var feed = record.Store == StoreKind.Apple && record.StoreConnectionId is int connectionId ? salesFeeds.GetValueOrDefault(connectionId) : null;
            var recent = feed?.HasSales == true ? sales.GetValueOrDefault(record.ExternalId) : days.GetValueOrDefault(record.Id);
            var complete = record.Store switch
            {
                StoreKind.Apple => feed?.Complete == true,
                StoreKind.Google or StoreKind.Microsoft => completeRecords.Contains(record.Id),
                _ => false,
            };

            stores.Add((record.AppId, Total(record.Store, [periods.GetValueOrDefault((record.Store, record.ExternalId)), recent], complete)));
        }

        foreach (var (id, part) in ownStore)
            stores.Add((id, Total(null, [part], complete: true)));

        var byApp = stores.ToLookup(s => s.AppId, s => s.Total);

        var result = apps.Select(a => Fill(new AppDownloadTotalDto { AppId = a.Id, AppName = a.Name, Stores = Merge(byApp[a.Id]) }, byApp[a.Id]))
                         .Where(a => a.Stores.Count > 0 && (a.Downloads > 0 || !apps.First(x => x.Id == a.AppId).Hidden))
                         .OrderByDescending(a => a.Downloads ?? -1)
                         .ThenBy(a => a.AppName, StringComparer.CurrentCultureIgnoreCase)
                         .ToList();
        var counted = result.SelectMany(a => a.Stores).ToList();

        return Fill(new DownloadTotalsDto { Apps = result, Stores = Merge(counted) }, counted);
    }

    private static StoreDownloadTotalDto Total(StoreKind? store, Part[] parts, bool complete)
    {
        var known = parts.Where(p => p != null).ToList();

        return new StoreDownloadTotalDto
        {
            Store = store,
            Downloads = known.Count > 0 ? known.Sum(p => p.Downloads) : complete ? 0 : null,
            Complete = complete,
            Since = known.Count > 0 ? known.Min(p => p.Since) : null,
        };
    }

    /// <summary>
    /// One row per store, the own store last.
    /// </summary>
    private static List<StoreDownloadTotalDto> Merge(IEnumerable<StoreDownloadTotalDto> totals)
        => [.. totals.GroupBy(t => t.Store).OrderBy(g => g.Key == null).ThenBy(g => g.Key).Select(g => Fill(new StoreDownloadTotalDto { Store = g.Key }, [.. g]))];

    private static T Fill<T>(T target, IEnumerable<StoreDownloadTotalDto> parts) where T : DownloadTotalDto
    {
        var list = parts.ToList();

        target.Downloads = list.Any(p => p.Downloads.HasValue) ? list.Sum(p => p.Downloads ?? 0) : null;
        target.Complete = list.Count > 0 && list.All(p => p.Complete);
        target.Since = list.Min(p => p.Since);

        return target;
    }
}
