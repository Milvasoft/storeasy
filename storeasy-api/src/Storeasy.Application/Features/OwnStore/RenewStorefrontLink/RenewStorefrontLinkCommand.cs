using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.RenewStorefrontLink;

/// <summary>
/// Replaces the key in the link of an app that only people with the link open; the old link stops working.
/// </summary>
[OrgAuth(OrgPermission.EditContent)]
public record RenewStorefrontLinkCommand : ICommand<StorefrontAppDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App of the store.
    /// </summary>
    public int StorefrontAppId { get; set; }
}
