using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.RemoveRevenueCatConnection;

/// <summary>
/// Removes a RevenueCat key of the organization and the project links that use it.
/// </summary>
[OrgAuth(OrgPermission.ManageConnections)]
public record RemoveRevenueCatConnectionCommand : ICommand<int>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Connection to remove; may be left out while the organization has only one.
    /// </summary>
    public int? ConnectionId { get; set; }
}
