using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.EasDtos;

namespace Storeasy.Application.Features.Eas.GetEasSettings;

/// <summary>
/// The organization's EAS build settings.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetEasSettingsQuery : IQuery<EasSettingsDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }
}
