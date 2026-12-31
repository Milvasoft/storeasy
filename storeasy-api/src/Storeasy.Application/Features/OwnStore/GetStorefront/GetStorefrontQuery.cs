using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.GetStorefront;

/// <summary>
/// Reads the organization's own store and the apps in it.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetStorefrontQuery : IQuery<StorefrontOverviewDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }
}
