using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.MsStoreDtos;

namespace Storeasy.Application.Features.MsStore.GetMsSavedDraftDetail;

/// <summary>
/// Opens one saved Microsoft Store draft: its listings, images, packages and price, and the whole submission as JSON. The
/// submission can hold certification notes with a test account, so this needs the permission that edits content.
/// </summary>
[OrgAuth(OrgPermission.EditContent)]
public record GetMsSavedDraftDetailQuery : IQuery<MsSavedDraftDetailDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Saved draft.
    /// </summary>
    public long SavedDraftId { get; set; }
}
