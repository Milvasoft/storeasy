using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.GetMarketingProject;

/// <summary>
/// One project of the marketing screen in detail: its figures and days for a period, and per site the visits, Google Search
/// results, largest visit sources, searches and search landing pages.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetMarketingProjectQuery : IQuery<MarketingProjectDetailDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App of the project; leave out for a site without an app.
    /// </summary>
    public int? AppId { get; set; }

    /// <summary>
    /// Site of the project, for a site without an app.
    /// </summary>
    public int? SiteId { get; set; }

    /// <summary>
    /// First day.
    /// </summary>
    public DateOnly? From { get; set; }

    /// <summary>
    /// Last day.
    /// </summary>
    public DateOnly? To { get; set; }

    /// <summary>
    /// Last days ending yesterday, when no dates are given (default 30).
    /// </summary>
    public int? Days { get; set; }
}
