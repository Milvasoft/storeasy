using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.EasDtos;

namespace Storeasy.Application.Features.Eas.GetEasUsage;

/// <summary>
/// How much of the EAS builds included in the plan of the Expo account behind an app is used in this billing period, when it is renewed, and which starts would be charged.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetEasUsageQuery : IQuery<EasUsageDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App.
    /// </summary>
    public int AppId { get; set; }

    /// <summary>
    /// Ask Expo again instead of using a value read a short time ago.
    /// </summary>
    public bool Refresh { get; set; }
}
