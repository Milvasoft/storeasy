using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.SetVendorNumber;

/// <summary>
/// Sets or clears the vendor number of an App Store Connect connection (App Store Connect, Payments and Financial Reports). Not a secret. Audited; when set, the sales reports are read right away.
/// </summary>
[OrgAuth(OrgPermission.ManageConnections)]
public record SetVendorNumberCommand : ICommand<string>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App Store Connect connection.
    /// </summary>
    public int ConnectionId { get; set; }

    /// <summary>
    /// Vendor number; empty clears it.
    /// </summary>
    public string VendorNumber { get; set; }
}
