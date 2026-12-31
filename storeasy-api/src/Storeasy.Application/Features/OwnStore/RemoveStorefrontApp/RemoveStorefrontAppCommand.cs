using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.RemoveStorefrontApp;

/// <summary>
/// Removes an app and its releases from the own store. The app itself and its packages stay.
/// </summary>
[OrgAuth(OrgPermission.ReleaseProduction)]
public record RemoveStorefrontAppCommand : ICommand<int>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App of the store.
    /// </summary>
    public int StorefrontAppId { get; set; }
}
