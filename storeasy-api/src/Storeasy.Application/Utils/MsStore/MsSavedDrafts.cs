using Storeasy.Application.Dtos.MsStoreDtos;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Domain.MsStore;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Storeasy.Application.Utils.MsStore;

/// <summary>
/// A file of a draft that the last published submission does not have. Partner Center drops it with the draft, so a new
/// draft needs it uploaded again.
/// </summary>
public sealed class MsDraftFile
{
    /// <summary>
    /// File name in the old draft.
    /// </summary>
    public string FileName { get; set; }

    /// <summary>
    /// Whether it is a package (otherwise a listing image).
    /// </summary>
    public bool IsPackage { get; set; }

    /// <summary>
    /// Package version, when Partner Center read it.
    /// </summary>
    public string Version { get; set; }

    /// <summary>
    /// Package architecture, when Partner Center read it.
    /// </summary>
    public string Architecture { get; set; }

    /// <summary>
    /// Path in the new draft's ZIP archive; null when storeasy does not have the file.
    /// </summary>
    public string EntryName { get; set; }

    /// <summary>
    /// Object key of the file in storeasy's storage; null when storeasy does not have it.
    /// </summary>
    public string ObjectKey { get; set; }
}

/// <summary>
/// The sealed content of a <see cref="MsSavedDraft"/>: all a retried job needs to go on without the old draft.
/// </summary>
public sealed class MsSavedDraftContent
{
    /// <summary>
    /// The draft that is deleted.
    /// </summary>
    public JsonObject Draft { get; set; }

    /// <summary>
    /// The draft whose content is taken over, when it is another one (an earlier saved draft).
    /// </summary>
    public JsonObject Source { get; set; }

    /// <summary>
    /// Files the plan promised to upload again.
    /// </summary>
    public List<MsDraftFile> Files { get; set; } = [];
}

/// <summary>
/// Seals, opens and finds saved Microsoft Store drafts.
/// </summary>
public static class MsSavedDrafts
{
    /// <summary>
    /// Copy of a submission without its upload address (a signed URL that must not be kept).
    /// </summary>
    /// <param name="submission"></param>
    /// <returns></returns>
    public static JsonObject WithoutUploadUrl(JsonObject submission)
    {
        var copy = submission?.DeepClone().AsObject();

        copy?.Remove("fileUploadUrl");

        return copy;
    }

    /// <summary>
    /// Seals <paramref name="content"/> into <paramref name="row"/>.
    /// </summary>
    /// <param name="protector"></param>
    /// <param name="row"></param>
    /// <param name="content"></param>
    public static void Seal(ISecretProtector protector, MsSavedDraft row, MsSavedDraftContent content)
    {
        var plain = JsonSerializer.SerializeToUtf8Bytes(content);

        try
        {
            var sealedContent = protector.Protect(plain, StoreSecretContext.MsSavedDraft(row.OrganizationId));

            row.EncryptedContent = sealedContent.EncryptedSecret;
            row.EncryptedDataKey = sealedContent.EncryptedDataKey;
            row.KeyVersion = sealedContent.KeyVersion;
        }
        finally
        {
            Array.Clear(plain);
        }
    }

    /// <summary>
    /// Opens the content of <paramref name="row"/>.
    /// </summary>
    /// <param name="protector"></param>
    /// <param name="row"></param>
    /// <returns></returns>
    public static MsSavedDraftContent Open(ISecretProtector protector, MsSavedDraft row)
    {
        var plain = protector.Unprotect(new ProtectedSecret(row.EncryptedContent, row.EncryptedDataKey, row.KeyVersion), StoreSecretContext.MsSavedDraft(row.OrganizationId));

        try
        {
            return JsonSerializer.Deserialize<MsSavedDraftContent>(plain);
        }
        finally
        {
            Array.Clear(plain);
        }
    }

    /// <summary>
    /// The saved draft a re-creation takes its content from: the one the change names, or the latest unfinished one of the
    /// same app, flight or add-on. With a pending draft an unfinished one counts only when that draft is the one it created
    /// and nobody touched it since; otherwise its id comes back as waiting, for a remark in the plan.
    /// </summary>
    /// <param name="savedDraftRepository"></param>
    /// <param name="organizationId"></param>
    /// <param name="storeAppId"></param>
    /// <param name="target"></param>
    /// <param name="change"></param>
    /// <param name="pendingSubmissionId">The pending draft; null when there is none.</param>
    /// <param name="pendingUntouched">Whether that draft is still as storeasy left it.</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public static async Task<(MsSavedDraft Source, long? WaitingId)> FindSourceAsync(this IStoreasyRepositoryBase<MsSavedDraft> savedDraftRepository,
                                                                                       int organizationId,
                                                                                       int storeAppId,
                                                                                       MsSubmissionTarget target,
                                                                                       MsChangeInputDto change,
                                                                                       string pendingSubmissionId,
                                                                                       bool pendingUntouched,
                                                                                       CancellationToken cancellationToken)
    {
        var id = change.Recreate?.SavedDraftId;
        var flightId = string.IsNullOrEmpty(change.FlightId) ? null : change.FlightId;
        var addonStoreId = string.IsNullOrEmpty(change.AddonStoreId) ? null : change.AddonStoreId;

        if (id == null)
        {
            var unfinished = (await savedDraftRepository.GetAllAsync(d => d.OrganizationId == organizationId
                                                                                                      && d.StoreAppId == storeAppId
                                                                                                      && d.Target == target
                                                                                                      && d.FlightId == flightId
                                                                                                      && d.AddonStoreId == addonStoreId
                                                                                                      && (d.State != MsSavedDraftState.Saved || pendingSubmissionId == null)
                                                                                                      && d.State != MsSavedDraftState.Completed,
                                                                                                 projection: d => new MsSavedDraft { Id = d.Id, NewSubmissionId = d.NewSubmissionId },
                                                                                                 cancellationToken: cancellationToken)).MaxBy(d => d.Id);

            if (unfinished == null)
                return (null, null);

            if (pendingSubmissionId != null && (!pendingUntouched || unfinished.NewSubmissionId != pendingSubmissionId))
                return (null, unfinished.Id);

            id = unfinished.Id;
        }

        var source = await savedDraftRepository.GetFirstOrDefaultAsync(d => d.Id == id
                                                                                                  && d.OrganizationId == organizationId
                                                                                                  && d.StoreAppId == storeAppId
                                                                                                  && d.Target == target
                                                                                                  && d.FlightId == flightId
                                                                                                  && d.AddonStoreId == addonStoreId,
                                                                                             cancellationToken: cancellationToken);

        return (source, null);
    }
}
