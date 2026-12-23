namespace Storeasy.Application.Dtos.MsStoreDtos;

/// <summary>
/// The content of a saved Microsoft Store draft.
/// </summary>
public class MsSavedDraftDetailDto
{
    /// <summary>
    /// Saved draft id.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// The draft as storeasy reads it: listings, images, packages, price or add-on content.
    /// </summary>
    public MsContentDto Content { get; set; }

    /// <summary>
    /// The whole submission as JSON, as Partner Center answered it (without the upload address).
    /// </summary>
    public string Json { get; set; }
}
