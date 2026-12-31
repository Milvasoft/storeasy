using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.PublishStorefrontRelease;

/// <summary>
/// Publishes an uploaded APK in the own store; people download it from then on.
/// </summary>
[OrgAuth(OrgPermission.ReleaseProduction)]
public record PublishStorefrontReleaseCommand : ICommand<StorefrontReleaseDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App of the store.
    /// </summary>
    public int StorefrontAppId { get; set; }

    /// <summary>
    /// Intake session of the APK.
    /// </summary>
    public long SessionId { get; set; }

    /// <summary>
    /// What is new; optional.
    /// </summary>
    public string Notes { get; set; }
}
