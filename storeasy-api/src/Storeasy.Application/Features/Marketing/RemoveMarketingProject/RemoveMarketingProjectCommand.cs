using Milvasoft.Components.CQRS.Command;

namespace Storeasy.Application.Features.Marketing.RemoveMarketingProject;

/// <summary>
/// Takes a marketing project apart. Its apps, sites and packages stay, each with a row of its own again.
/// </summary>
[OrgAuth(OrgPermission.EditContent)]
public record RemoveMarketingProjectCommand : ICommand<int>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Project to take apart.
    /// </summary>
    public int ProjectId { get; set; }
}
