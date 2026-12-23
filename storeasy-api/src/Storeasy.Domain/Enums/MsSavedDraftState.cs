using System.ComponentModel;

namespace Storeasy.Domain.Enums;

/// <summary>
/// How far the re-creation of a Microsoft Store draft got (<c>MsSavedDraft</c>). A retried job continues from here.
/// </summary>
public enum MsSavedDraftState : byte
{
    /// <summary>
    /// The old draft's content is saved; the draft may still exist in the store.
    /// </summary>
    [Description("Saved")]
    Saved = 1,

    /// <summary>
    /// The old draft was deleted; the new one is not known yet.
    /// </summary>
    [Description("Old draft deleted")]
    Deleted = 2,

    /// <summary>
    /// The new draft exists; the saved content is not written into it yet.
    /// </summary>
    [Description("New draft created")]
    Created = 3,

    /// <summary>
    /// The saved content is written; its files may not be uploaded yet.
    /// </summary>
    [Description("New draft updated")]
    Updated = 4,

    /// <summary>
    /// Everything chosen is in the new draft.
    /// </summary>
    [Description("Completed")]
    Completed = 5,
}
