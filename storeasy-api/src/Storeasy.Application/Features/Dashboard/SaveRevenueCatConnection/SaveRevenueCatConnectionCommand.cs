using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.RevenueDtos;
using Milvasoft.Interception.Interceptors.Logging;

namespace Storeasy.Application.Features.Dashboard.SaveRevenueCatConnection;

/// <summary>
/// Saves or replaces the organization's RevenueCat secret API key (v2). RevenueCat lists the key's projects first; the key is sealed and never returned.
/// </summary>
[OrgAuth(OrgPermission.ManageConnections)]
public record SaveRevenueCatConnectionCommand : ICommand<RevenueCatConnectionDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// The secret API key (v2).
    /// </summary>
    [LogMasked]
    public string Key { get; set; }
}
