using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.EasDtos;

namespace Storeasy.Application.Features.Eas.GetEasPreflight;

/// <summary>
/// Checks an iOS build before it starts: the entitlements the app config asks for against the App ID and the signing files EAS holds. Read only.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetEasPreflightQuery : IQuery<EasPreflightDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App.
    /// </summary>
    public int AppId { get; set; }

    /// <summary>
    /// Build profile of eas.json.
    /// </summary>
    public string Profile { get; set; }

    /// <summary>
    /// Branch, tag or commit to read the app config at; the default branch when empty.
    /// </summary>
    public string GitRef { get; set; }
}
