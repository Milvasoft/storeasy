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

    /// <summary>Seals and saves the RevenueCat key after RevenueCat listed its projects.</summary>
    Task<Response<RevenueCatConnectionDto>> SaveRevenueCatAsync(int organizationId, string key, CancellationToken cancellationToken);

    /// <summary>Removes the RevenueCat key and the project links.</summary>
    Task<Response<int>> RemoveRevenueCatAsync(int organizationId, CancellationToken cancellationToken);

    /// <summary>The RevenueCat projects the key reaches, with the app each is linked to.</summary>
    Task<Response<List<RevenueCatProjectDto>>> ListRevenueCatProjectsAsync(int organizationId, CancellationToken cancellationToken);

    /// <summary>Links an app to a RevenueCat project, or unlinks it with an empty project.</summary>
    Task<Response<RevenueCatProjectDto>> LinkRevenueCatProjectAsync(int organizationId, int appId, string projectId, CancellationToken cancellationToken);

    /// <summary>The revenue report of a period, filtered.</summary>
    Task<Response<RevenueReportDto>> GetRevenueAsync(RevenueFilter filter, CancellationToken cancellationToken);
}
