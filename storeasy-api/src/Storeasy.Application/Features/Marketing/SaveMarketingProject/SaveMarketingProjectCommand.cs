using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.MarketingDtos;
using Storeasy.Domain.Analytics;

namespace Storeasy.Application.Features.Marketing.SaveMarketingProject;

/// <summary>
/// Puts apps, sites, package groups and packages together as one project of the marketing screen, or changes one. A part taken
/// from another project leaves it.
/// </summary>
[OrgAuth(OrgPermission.EditContent)]
public record SaveMarketingProjectCommand : ICommand<MarketingProjectNameDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Project to change; empty adds one.
    /// </summary>
    public int? ProjectId { get; set; }

    /// <summary>
    /// Name shown on the marketing screen.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// All of its parts.
    /// </summary>
    public List<MarketingPart> Parts { get; set; }
}
