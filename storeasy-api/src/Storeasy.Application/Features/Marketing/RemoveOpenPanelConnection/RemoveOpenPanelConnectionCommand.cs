using Milvasoft.Components.CQRS.Command;

namespace Storeasy.Application.Features.Marketing.RemoveOpenPanelConnection;

/// <summary>
/// Removes the organization's OpenPanel connection. The sites and the days already read stay.
/// </summary>
[OrgAuth(OrgPermission.ManageConnections)]
public record RemoveOpenPanelConnectionCommand : ICommand<int>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }
}
