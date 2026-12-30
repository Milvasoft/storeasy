using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.GetOpenPanelProjects;

/// <summary>
/// The projects the organization's OpenPanel client reaches, with the marketing site that uses each. Asks OpenPanel.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetOpenPanelProjectsQuery : IQuery<List<OpenPanelProjectDto>>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }
}
