using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Stores;

namespace Storeasy.Application.Interfaces;

/// <summary>
/// App Store subscription reports (docs/dashboard.md): active subscriptions, trials, offers and billing problems per day, and
/// what happened to the subscriptions. Read next to the sales report with the same key, kept apart from its revenue.
/// </summary>
public interface ISubscriptionReportService
{
    /// <summary>
    /// Reads and stores the subscription reports of one App Store Connect connection whose sales report was read, and notes how
    /// far it got on <paramref name="feed"/> (saved by the caller). An account without subscriptions is not an error; a report
    /// that cannot be read is noted on the feed and not thrown, so the sales report keeps working.
    /// </summary>
    Task SyncAsync(IStoreJobContext context, StoreConnection connection, string secretJson, RevenueFeed feed, IReadOnlyCollection<StoreApp> records, CancellationToken cancellationToken);

    /// <summary>
    /// The figures of a period: the organization's (or one app's) total with its products and events, null without
    /// subscriptions, and each app's.
    /// </summary>
    Task<(SubscriptionFiguresDto Total, Dictionary<int, SubscriptionFiguresDto> ByApp)> GetFiguresAsync(int organizationId, int? appId, DateOnly from, DateOnly to, string currency, ExchangeRates rates, CancellationToken cancellationToken);
}
