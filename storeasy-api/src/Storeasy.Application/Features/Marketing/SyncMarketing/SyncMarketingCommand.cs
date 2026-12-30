using Milvasoft.Components.CQRS.Command;

namespace Storeasy.Application.Features.Marketing.SyncMarketing;

/// <summary>
/// Queues a read of the organization's sites from OpenPanel now. Returns the job ids.
/// </summary>
[OrgAuth(OrgPermission.EditContent)]
public record SyncMarketingCommand : ICommand<List<long>>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }
}
