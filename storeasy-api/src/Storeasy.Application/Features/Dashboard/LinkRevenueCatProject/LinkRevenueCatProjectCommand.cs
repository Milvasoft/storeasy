using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.LinkRevenueCatProject;

/// <summary>
/// Links an app to a RevenueCat project (or unlinks it with an empty project) and queues a read of its metrics.
/// </summary>
[OrgAuth(OrgPermission.EditContent)]
public record LinkRevenueCatProjectCommand : ICommand<RevenueCatProjectDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App.
    /// </summary>
    public int AppId { get; set; }

    /// <summary>
    /// RevenueCat project id; empty unlinks.
    /// </summary>
    public string ProjectId { get; set; }

    /// <summary>
    /// RevenueCat connection that reaches the project; empty looks behind every key.
    /// </summary>
    public int? ConnectionId { get; set; }
}
