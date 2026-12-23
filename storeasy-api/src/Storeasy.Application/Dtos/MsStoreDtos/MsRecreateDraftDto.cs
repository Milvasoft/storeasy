namespace Storeasy.Application.Dtos.MsStoreDtos;

/// <summary>
/// What a re-created draft takes over from the old one. The new draft starts as a copy of the last published submission,
/// so a part that is not taken over goes back to its published value.
/// </summary>
public class MsRecreateDraftDto
{
    /// <summary>
    /// Listing texts with the release notes, languages included (app and add-on drafts).
    /// </summary>
    public bool Listings { get; set; } = true;

    /// <summary>
    /// Listing images with their captions and order.
    /// </summary>
    public bool Images { get; set; } = true;

    /// <summary>
    /// Price, trial, market prices and visibility.
    /// </summary>
    public bool Pricing { get; set; } = true;

    /// <summary>
    /// The other settings of the submission: category, hardware preferences, certification notes and so on.
    /// </summary>
    public bool Metadata { get; set; } = true;

    /// <summary>
    /// Packages and their gradual rollout. A package that was never published is uploaded again from storeasy's storage.
    /// </summary>
    public bool Packages { get; set; } = true;

    /// <summary>
    /// File names of packages the new draft must not ship (the previous version): published ones are marked for removal,
    /// ones that only the old draft has are not taken over.
    /// </summary>
    public List<string> RemovePackageFileNames { get; set; } = [];

    /// <summary>
    /// Takes the content from an earlier saved draft instead of the pending one. Left out, storeasy picks the saved draft
    /// of an unfinished re-creation by itself.
    /// </summary>
    public long? SavedDraftId { get; set; }
}
