using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.SyncRevenue;

/// <summary>
/// Queues a read of the sales reports (and of RevenueCat when a key is set) now. Returns the job ids.
/// </summary>
[OrgAuth(OrgPermission.EditContent)]
public record SyncRevenueCommand : ICommand<List<long>>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }
}
