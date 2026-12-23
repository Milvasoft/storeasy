using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.EasDtos;

namespace Storeasy.Application.Features.Eas.SaveEasSettings;

/// <summary>
/// Chooses whether EAS builds that would be charged are refused (the default) or allowed.
/// </summary>
[OrgAuth(OrgPermission.ManageConnections)]
public record SaveEasSettingsCommand : ICommand<EasSettingsDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Refuse a build once the included builds are used up.
    /// </summary>
    public bool BlockPaidBuilds { get; set; } = true;
}
