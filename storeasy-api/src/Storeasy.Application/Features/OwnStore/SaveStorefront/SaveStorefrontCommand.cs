using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.SaveStorefront;

/// <summary>
/// Creates the organization's own store, or changes its address, texts and whether it is open.
/// </summary>
[OrgAuth(OrgPermission.ManageOrganization)]
public record SaveStorefrontCommand : ICommand<StorefrontDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Address of the store page (<c>/store/{slug}</c>): lower case letters, digits and hyphens.
    /// </summary>
    public string Slug { get; set; }

    /// <summary>
    /// Name on the store page.
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// Text under the name; optional.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// False keeps the store to the members of the organization.
    /// </summary>
    public bool IsOpen { get; set; }
}
