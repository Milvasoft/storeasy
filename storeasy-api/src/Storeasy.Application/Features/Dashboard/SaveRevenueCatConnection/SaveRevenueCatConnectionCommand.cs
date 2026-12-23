using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.RevenueDtos;
using Milvasoft.Interception.Interceptors.Logging;

namespace Storeasy.Application.Features.Dashboard.SaveRevenueCatConnection;

/// <summary>
/// Adds a named RevenueCat secret API key (v2), or replaces the key or the name of an existing one. RevenueCat lists the key's projects first; the key is sealed and never returned.
/// </summary>
[OrgAuth(OrgPermission.ManageConnections)]
public record SaveRevenueCatConnectionCommand : ICommand<RevenueCatConnectionDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Connection to change; empty adds a new one.
    /// </summary>
    public int? ConnectionId { get; set; }

    /// <summary>
    /// Name of the connection; empty keeps it, or takes the project's name for a new one.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The secret API key (v2); may be left out when only the name of an existing connection changes.
    /// </summary>
    [LogMasked]
    public string Key { get; set; }
}
