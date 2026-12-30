using Storeasy.Application.Interfaces;
using Storeasy.Domain.Enums;

namespace Storeasy.Infrastructure.Marketing;

/// <summary>
/// <see cref="StoreJobKind.SyncMarketing"/>: reads the visits and Google Search results of the organization's sites.
/// </summary>
/// <param name="marketingService"></param>
public sealed class SyncMarketingJobHandler(IMarketingService marketingService) : IStoreJobHandler
{
    private readonly IMarketingService _marketingService = marketingService;

    /// <inheritdoc/>
    public StoreJobKind Kind => StoreJobKind.SyncMarketing;

    /// <inheritdoc/>
    public async Task<StoreJobOutcome> ExecuteAsync(IStoreJobContext context, CancellationToken cancellationToken)
    {
        var summary = await _marketingService.SyncAsync(context, cancellationToken);

        return new StoreJobOutcome($"OpenPanel: {summary.Sites} sites read, {summary.Rows} days.{(summary.Failed.Count == 0 ? string.Empty : $" Not read: {string.Join("; ", summary.Failed)}.")}", summary);
    }
}
