using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.GetRevenueSources;

/// <summary>
/// The organization's revenue sources: each store connection's sales report reading (vendor number, reports bucket, state), the RevenueCat keys and project links, the reporting currency.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetRevenueSourcesQuery : IQuery<RevenueSourcesDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }
}
