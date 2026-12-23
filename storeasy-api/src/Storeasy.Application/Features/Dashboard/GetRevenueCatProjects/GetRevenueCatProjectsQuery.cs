using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.GetRevenueCatProjects;

/// <summary>
/// The RevenueCat projects the organization's keys reach, with the app each is linked to.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetRevenueCatProjectsQuery : IQuery<List<RevenueCatProjectDto>>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// One connection; empty asks with every key.
    /// </summary>
    public int? ConnectionId { get; set; }
}
