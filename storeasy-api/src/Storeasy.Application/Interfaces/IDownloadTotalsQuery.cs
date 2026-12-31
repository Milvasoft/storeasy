using Storeasy.Application.Dtos.StoreMetricDtos;

namespace Storeasy.Application.Interfaces;

/// <summary>
/// Counts the downloads of the apps over all time: the closed periods kept for good, the daily rows after them and the
/// organization's own store.
/// </summary>
public interface IDownloadTotalsQuery
{
    /// <summary>
    /// The totals of the organization's apps, or of one app.
    /// </summary>
    /// <param name="organizationId"></param>
    /// <param name="appId">Only this app; null for every app.</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<DownloadTotalsDto> GetAsync(int organizationId, int? appId, CancellationToken cancellationToken);
}
