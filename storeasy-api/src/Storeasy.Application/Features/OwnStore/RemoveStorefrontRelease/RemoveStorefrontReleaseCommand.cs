using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.RemoveStorefrontRelease;

/// <summary>
/// Removes a release from the own store. When it was the one people download, nothing is offered until another is chosen.
/// </summary>
[OrgAuth(OrgPermission.ReleaseProduction)]
public record RemoveStorefrontReleaseCommand : ICommand<int>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Release.
    /// </summary>
    public int ReleaseId { get; set; }
}
