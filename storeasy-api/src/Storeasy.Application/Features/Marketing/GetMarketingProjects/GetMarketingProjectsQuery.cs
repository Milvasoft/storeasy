using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.GetMarketingProjects;

/// <summary>
/// The projects the organization put together, and the apps, sites, package groups and packages a project can be made of.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetMarketingProjectsQuery : IQuery<MarketingProjectsDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }
}
