using Storeasy.Application.Utils.Revenue;

namespace Storeasy.Application.Interfaces;

/// <summary>
/// RevenueCat API v2 (<c>https://api.revenuecat.com/v2</c>, <c>Authorization: Bearer</c> with a secret v2 key), read only.
/// Failures throw <c>StoreCallException</c>.
/// </summary>
public interface IRevenueCatApi
{
    /// <summary><c>GET /projects</c>: the projects the key reaches.</summary>
    Task<List<RevenueCatProject>> ListProjectsAsync(string key, CancellationToken cancellationToken);

    /// <summary><c>GET /projects/{project_id}/metrics/overview</c> in <paramref name="currency"/>.</summary>
    Task<RevenueCatOverview> GetOverviewAsync(string key, string projectId, string currency, CancellationToken cancellationToken);

    /// <summary><c>GET /projects/{project_id}/charts/revenue</c> by day in <paramref name="currency"/>.</summary>
    Task<Dictionary<DateOnly, decimal>> GetDailyRevenueAsync(string key, string projectId, string currency, DateOnly from, DateOnly to, CancellationToken cancellationToken);
}
