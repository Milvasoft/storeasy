using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.RemoveRevenueCatConnection;

/// <summary>
/// Removes the organization's RevenueCat key and the apps' project links.
/// </summary>
[OrgAuth(OrgPermission.ManageConnections)]
public record RemoveRevenueCatConnectionCommand : ICommand<int>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }
}
