using Storeasy.Application.Utils.Marketing;
using Storeasy.Domain.JsonModels;

namespace Storeasy.Application.Interfaces;

/// <summary>
/// The OpenPanel API (openpanel.dev/docs/api), read only, with a root client (<c>openpanel-client-id</c> and
/// <c>openpanel-client-secret</c>). Failures throw <c>StoreCallException</c>.
/// </summary>
public interface IOpenPanelApi
{
    /// <summary><c>GET /manage/projects</c>: the projects of the client's OpenPanel organization.</summary>
    Task<List<OpenPanelProject>> ListProjectsAsync(OpenPanelAccess access, CancellationToken cancellationToken);

    /// <summary><c>GET /insights/{projectId}/overview</c> by day, both days included.</summary>
    Task<List<OpenPanelTrafficDay>> GetTrafficAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary><c>GET /insights/{projectId}/gsc/overview</c> by day, both days included; empty without Search Console.</summary>
    Task<List<OpenPanelSearchDay>> GetSearchAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary><c>GET /insights/{projectId}/traffic/referrers</c>: visits by the name of their source.</summary>
    Task<List<SiteHighlight>> GetReferrersAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, int limit, CancellationToken cancellationToken);

    /// <summary><c>GET /insights/{projectId}/gsc/queries</c>: Google searches by clicks.</summary>
    Task<List<SiteHighlight>> GetSearchQueriesAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, int limit, CancellationToken cancellationToken);

    /// <summary><c>GET /insights/{projectId}/gsc/pages</c>: pages opened from Google Search by clicks.</summary>
    Task<List<SiteHighlight>> GetSearchPagesAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, int limit, CancellationToken cancellationToken);
}
