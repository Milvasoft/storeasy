using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.GetStorefrontApp;

/// <summary>
/// Reads an app of the own store with its releases and the uploaded APK packages that can be published.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetStorefrontAppQuery : IQuery<StorefrontAppDetailDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App of the store.
    /// </summary>
    public int StorefrontAppId { get; set; }
}
