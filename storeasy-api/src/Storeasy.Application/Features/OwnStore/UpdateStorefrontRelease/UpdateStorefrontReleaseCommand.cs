using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.UpdateStorefrontRelease;

/// <summary>
/// Changes the notes of a release of the own store, or offers an earlier release for download again.
/// </summary>
[OrgAuth(OrgPermission.ReleaseProduction)]
public record UpdateStorefrontReleaseCommand : ICommand<StorefrontReleaseDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Release.
    /// </summary>
    public int ReleaseId { get; set; }

    /// <summary>
    /// What is new; empty (null) keeps the notes.
    /// </summary>
    public string Notes { get; set; }

    /// <summary>
    /// True offers this release for download.
    /// </summary>
    public bool MakeCurrent { get; set; }
}
