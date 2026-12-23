using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Interfaces;

/// <summary>
/// Revenue (docs/dashboard.md): the stores' sales reports read with the existing connections, ECB rates, RevenueCat
/// metrics, and the revenue report the dashboard and the app pages show. Read only towards every service.
/// </summary>
public interface IRevenueService
{
    /// <summary>Reads the sales reports of every store connection of the job's organization (the sync job).</summary>
    Task<RevenueSyncSummary> SyncStoresAsync(IStoreJobContext context, CancellationToken cancellationToken);

    /// <summary>Reads RevenueCat for every linked app of the organization (the sync job).</summary>
    Task<RevenueSyncSummary> SyncRevenueCatAsync(IStoreJobContext context, CancellationToken cancellationToken);

    /// <summary>Queues both reads for the organization ("sync now").</summary>
    Task<Response<List<long>>> QueueAsync(int organizationId, CancellationToken cancellationToken);

    /// <summary>Queues the daily reads of every organization with a revenue source (the schedule).</summary>
    Task<int> QueueScheduledAsync(CancellationToken cancellationToken);

    /// <summary>The revenue sources of the organization and their state.</summary>
    Task<Response<RevenueSourcesDto>> GetSourcesAsync(int organizationId, CancellationToken cancellationToken);

    /// <summary>Sets or clears an App Store Connect connection's vendor number.</summary>
    Task<Response<string>> SetVendorNumberAsync(int organizationId, int connectionId, string vendorNumber, CancellationToken cancellationToken);

    /// <summary>Sets the organization's reporting currency.</summary>
    Task<Response<string>> SetReportingCurrencyAsync(int organizationId, string currency, CancellationToken cancellationToken);

    /// <summary>
    /// Seals and adds a RevenueCat key after RevenueCat listed its projects, or replaces the key (when given) and the name of
    /// connection <paramref name="connectionId"/>.
    /// </summary>
    Task<Response<RevenueCatConnectionDto>> SaveRevenueCatAsync(int organizationId, int? connectionId, string name, string key, CancellationToken cancellationToken);

    /// <summary>Removes a RevenueCat key and its project links; the id may be left out while there is only one.</summary>
    Task<Response<int>> RemoveRevenueCatAsync(int organizationId, int? connectionId, CancellationToken cancellationToken);

    /// <summary>The RevenueCat projects every key (or one connection's) reaches, with the app each is linked to.</summary>
    Task<Response<List<RevenueCatProjectDto>>> ListRevenueCatProjectsAsync(int organizationId, int? connectionId, CancellationToken cancellationToken);

    /// <summary>Links an app to a RevenueCat project through the connection that reaches it, or unlinks it with an empty project.</summary>
    Task<Response<RevenueCatProjectDto>> LinkRevenueCatProjectAsync(int organizationId, int appId, string projectId, int? connectionId, CancellationToken cancellationToken);

    /// <summary>The revenue report of a period, filtered.</summary>
    Task<Response<RevenueReportDto>> GetRevenueAsync(RevenueFilter filter, CancellationToken cancellationToken);
}
