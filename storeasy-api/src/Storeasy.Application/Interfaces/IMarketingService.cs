using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application.Dtos.MarketingDtos;
using Storeasy.Application.Utils.Marketing;
using Storeasy.Domain.Analytics;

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
    /// as long as neither the address nor the client changes. With <paramref name="followProjects"/> every OpenPanel project
    /// gets a site, now and at every read; null keeps the saved choice.
    /// </summary>
    Task<Response<OpenPanelConnectionDto>> SaveConnectionAsync(int organizationId, string baseUrl, string clientId, string clientSecret, bool? followProjects, CancellationToken cancellationToken);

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

    /// <summary>The projects put together, and what a project can be made of.</summary>
    Task<Response<MarketingProjectsDto>> GetProjectsAsync(int organizationId, CancellationToken cancellationToken);

    /// <summary>Puts parts together as a project, or changes project <paramref name="projectId"/>. A part leaves the project it was in.</summary>
    Task<Response<MarketingProjectNameDto>> SaveProjectAsync(int organizationId, int? projectId, string name, List<MarketingPart> parts, CancellationToken cancellationToken);

    /// <summary>Takes a project apart; its parts stay.</summary>
    Task<Response<int>> RemoveProjectAsync(int organizationId, int projectId, CancellationToken cancellationToken);

    /// <summary>One row of the screen in detail; a part of a project answers with its project.</summary>
    Task<Response<MarketingProjectDetailDto>> GetProjectAsync(int organizationId, MarketingKey key, DateOnly? from, DateOnly? to, int? days, CancellationToken cancellationToken);
}
