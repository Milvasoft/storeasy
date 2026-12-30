using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.GetMarketingOverview;

/// <summary>
/// Every project of the organization side by side for a period, compared with the previous period of the same length: site
/// visits and Google Search results from OpenPanel, store page views, downloads and revenue; totals, daily figures and one
/// row per project (an app with its sites, or a site without an app).
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetMarketingOverviewQuery : IQuery<MarketingOverviewDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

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
