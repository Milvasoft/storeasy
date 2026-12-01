using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.GetRevenueCatProjects;

/// <summary>
/// The RevenueCat projects the key reaches, with the app each is linked to.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetRevenueCatProjectsQuery : IQuery<List<RevenueCatProjectDto>>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }
}
