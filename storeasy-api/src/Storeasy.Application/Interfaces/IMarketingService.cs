using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Interfaces;

/// <summary>
/// The marketing screen (docs/marketing.md): site visits and Google Search results read once a day from the organization's
/// OpenPanel into storeasy's own daily rows, next to the store page views, downloads and revenue storeasy already has. Opening
/// the screen never asks OpenPanel. Read only towards OpenPanel.
/// </summary>
public interface IMarketingService
{
    /// <summary>Reads every site of the job's organization from OpenPanel (the sync job).</summary>
    Task<MarketingSyncSummary> SyncAsync(IStoreJobContext context, CancellationToken cancellationToken);

    /// <summary>Queues a read of the organization's sites ("sync now").</summary>
    Task<Response<List<long>>> QueueAsync(int organizationId, CancellationToken cancellationToken);

    /// <summary>Queues the daily read of every organization with an OpenPanel and a site (the schedule).</summary>
    Task<int> QueueScheduledAsync(CancellationToken cancellationToken);

    /// <summary>The OpenPanel connection and the sites with their state.</summary>
    Task<Response<MarketingSourcesDto>> GetSourcesAsync(int organizationId, CancellationToken cancellationToken);

    /// <summary>
    /// Saves the organization's OpenPanel after it listed its projects with the client. An empty secret keeps the saved one,
    /// as long as neither the address nor the client changes.
    /// </summary>
    Task<Response<OpenPanelConnectionDto>> SaveConnectionAsync(int organizationId, string baseUrl, string clientId, string clientSecret, CancellationToken cancellationToken);

    /// <summary>Removes the OpenPanel connection. The sites and their days stay.</summary>
    Task<Response<int>> RemoveConnectionAsync(int organizationId, CancellationToken cancellationToken);

    /// <summary>The projects the OpenPanel client reaches, with the site that uses each.</summary>
    Task<Response<List<OpenPanelProjectDto>>> ListProjectsAsync(int organizationId, CancellationToken cancellationToken);

    /// <summary>Adds a site, or changes site <paramref name="siteId"/>. Another OpenPanel project starts its history again.</summary>
    Task<Response<MarketingSiteDto>> SaveSiteAsync(int organizationId, int? siteId, int? appId, string name, string url, string projectId, CancellationToken cancellationToken);

    /// <summary>Removes a site and its days from storeasy; nothing changes in OpenPanel.</summary>
    Task<Response<int>> RemoveSiteAsync(int organizationId, int siteId, CancellationToken cancellationToken);

    /// <summary>Every project of the organization side by side for a period.</summary>
    Task<Response<MarketingOverviewDto>> GetOverviewAsync(int organizationId, DateOnly? from, DateOnly? to, int? days, CancellationToken cancellationToken);

    /// <summary>One project in detail: an app, or a site without an app.</summary>
    Task<Response<MarketingProjectDetailDto>> GetProjectAsync(int organizationId, int? appId, int? siteId, DateOnly? from, DateOnly? to, int? days, CancellationToken cancellationToken);
}
