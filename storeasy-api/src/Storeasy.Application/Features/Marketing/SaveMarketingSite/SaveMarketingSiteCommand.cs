using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.SaveMarketingSite;

/// <summary>
/// Adds a marketing site measured by an OpenPanel project, or changes one. A site belongs to an app or stands on its own.
/// Another OpenPanel project starts the site's history again. Queues a read when the project is new.
/// </summary>
[OrgAuth(OrgPermission.EditContent)]
public record SaveMarketingSiteCommand : ICommand<MarketingSiteDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Site to change; empty adds one.
    /// </summary>
    public int? SiteId { get; set; }

    /// <summary>
    /// App the site belongs to; empty for a site without a store app.
    /// </summary>
    public int? AppId { get; set; }

    /// <summary>
    /// Name shown on the marketing screen.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Address of the site; optional.
    /// </summary>
    public string Url { get; set; }

    /// <summary>
    /// OpenPanel project that measures it.
    /// </summary>
    public string ProjectId { get; set; }
}
