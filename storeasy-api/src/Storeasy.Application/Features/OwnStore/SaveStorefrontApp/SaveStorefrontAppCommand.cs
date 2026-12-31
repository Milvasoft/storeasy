using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.SaveStorefrontApp;

/// <summary>
/// Adds an app to the own store, or changes its page. An app that is in no other store is created with its name.
/// </summary>
[OrgAuth(OrgPermission.EditContent)]
public record SaveStorefrontAppCommand : ICommand<StorefrontAppDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App of the store to change; empty adds one.
    /// </summary>
    public int? StorefrontAppId { get; set; }

    /// <summary>
    /// App to add; empty creates one with <see cref="Name"/>. Only read when adding.
    /// </summary>
    public int? AppId { get; set; }

    /// <summary>
    /// Name on the page.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// One line under the name; optional.
    /// </summary>
    public string Summary { get; set; }

    /// <summary>
    /// Description; optional.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Who finds the app.
    /// </summary>
    public StorefrontVisibility Visibility { get; set; }

    /// <summary>
    /// Uploaded icon (purpose StorefrontImage); empty keeps the one there is.
    /// </summary>
    public long? IconAssetId { get; set; }

    /// <summary>
    /// True goes back to the icon of the app's store record.
    /// </summary>
    public bool RemoveIcon { get; set; }

    /// <summary>
    /// Screenshots (purpose StorefrontImage) in their order; empty keeps the ones there are, an empty list removes them.
    /// </summary>
    public List<long> ScreenshotAssetIds { get; set; }
}
