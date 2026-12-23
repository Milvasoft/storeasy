using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.IntakeDtos;

namespace Storeasy.Application.Features.Artifacts.RedeliverArtifactSession;

/// <summary>
/// Delivers a delivered, failed or held package again, for example after its draft was deleted in the store. The target
/// stays a test channel; production and review submission are never part of intake.
/// </summary>
[OrgAuth(OrgPermission.ReleaseTest)]
public record RedeliverArtifactSessionCommand : ICommand<ArtifactSessionDetailDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Session.
    /// </summary>
    public long SessionId { get; set; }
}
