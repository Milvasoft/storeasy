using Milvasoft.Components.CQRS.Command;

namespace Storeasy.Application.Features.Marketing.RemoveMarketingSite;

/// <summary>
/// Removes a marketing site and its daily figures from storeasy. Nothing changes in OpenPanel.
/// </summary>
[OrgAuth(OrgPermission.EditContent)]
public record RemoveMarketingSiteCommand : ICommand<int>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Site to remove.
    /// </summary>
    public int SiteId { get; set; }
}
