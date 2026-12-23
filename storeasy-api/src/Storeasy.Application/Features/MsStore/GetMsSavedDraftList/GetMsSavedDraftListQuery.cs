using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.MsStoreDtos;

namespace Storeasy.Application.Features.MsStore.GetMsSavedDraftList;

/// <summary>
/// Lists the Microsoft Store drafts storeasy saved before deleting them to create them again, newest first, without their
/// content. Database only.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetMsSavedDraftListQuery : IQuery<List<MsSavedDraftDto>>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Microsoft Store record.
    /// </summary>
    public int StoreAppId { get; set; }
}
