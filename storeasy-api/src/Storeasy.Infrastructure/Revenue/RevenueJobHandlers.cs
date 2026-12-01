using Storeasy.Application.Interfaces;
using Storeasy.Domain.Enums;

namespace Storeasy.Infrastructure.Revenue;

/// <summary>
/// <see cref="StoreJobKind.SyncRevenue"/>: reads the sales reports of the organization's store connections.
/// </summary>
/// <param name="revenueService"></param>
public sealed class SyncRevenueJobHandler(IRevenueService revenueService) : IStoreJobHandler
{
    private readonly IRevenueService _revenueService = revenueService;

    /// <inheritdoc/>
    public StoreJobKind Kind => StoreJobKind.SyncRevenue;

    /// <inheritdoc/>
    public async Task<StoreJobOutcome> ExecuteAsync(IStoreJobContext context, CancellationToken cancellationToken)
    {
        var summary = await _revenueService.SyncStoresAsync(context, cancellationToken);

        return new StoreJobOutcome($"Revenue: {summary.Sources} sources read, {summary.Rows} rows.{(summary.Failed.Count == 0 ? string.Empty : $" Not read: {string.Join("; ", summary.Failed)}.")}", summary);
    }
}

/// <summary>
/// <see cref="StoreJobKind.SyncRevenueCat"/>: reads RevenueCat for the organization's linked apps.
/// </summary>
/// <param name="revenueService"></param>
public sealed class SyncRevenueCatJobHandler(IRevenueService revenueService) : IStoreJobHandler
{
    private readonly IRevenueService _revenueService = revenueService;

    /// <inheritdoc/>
    public StoreJobKind Kind => StoreJobKind.SyncRevenueCat;

    /// <inheritdoc/>
    public async Task<StoreJobOutcome> ExecuteAsync(IStoreJobContext context, CancellationToken cancellationToken)
    {
        var summary = await _revenueService.SyncRevenueCatAsync(context, cancellationToken);

        return new StoreJobOutcome($"RevenueCat: {summary.Sources} projects read.{(summary.Failed.Count == 0 ? string.Empty : $" Not read: {string.Join("; ", summary.Failed)}.")}", summary);
    }
}
