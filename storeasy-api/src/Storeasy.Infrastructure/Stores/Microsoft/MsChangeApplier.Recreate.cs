using Milvasoft.DataAccess.EfCore.Utils;
using Storeasy.Application.Dtos.MsStoreDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.MsStore;
using Storeasy.Domain.Enums;
using Storeasy.Domain.MsStore;
using System.Text.Json.Nodes;

namespace Storeasy.Infrastructure.Stores.Microsoft;

/// <summary>
/// Re-creates a draft (<see cref="MsChangeKind.RecreateDraft"/>). The old draft's content is saved before anything is
/// deleted, and each step is noted on that row (<see cref="MsSavedDraft"/>), so a retried job continues where the former
/// attempt stopped. The new draft is never sent to certification.
/// </summary>
public sealed partial class MsChangeApplier
{
    private const string _anotherDraft = "Partner Center has another draft that is not an untouched copy of the published submission; storeasy does not overwrite it.";

    /// <summary>
    /// Saves the pending draft and what the plan promised to take over, before the first store write.
    /// </summary>
    private async Task<MsSavedDraft> SaveOldDraftAsync(IStoreJobContext context, MsProductContext product, MsChangeInputDto change, MsChangeEvaluation evaluation, CancellationToken cancellationToken)
    {
        var step = await context.BeginStepAsync("draft.save", StepDirection.Internal, cancellationToken: cancellationToken);
        var content = evaluation.Content;
        var row = new MsSavedDraft
        {
            OrganizationId = context.OrganizationId,
            StoreAppId = product.StoreAppId,
            Target = evaluation.Plan.Target,
            FlightId = string.IsNullOrEmpty(change.FlightId) ? null : change.FlightId,
            AddonStoreId = string.IsNullOrEmpty(change.AddonStoreId) ? null : change.AddonStoreId,
            OldSubmissionId = content.SubmissionIsPending ? content.SubmissionId : null,
            StoreJobId = context.JobId,
        };

        MsSavedDrafts.Seal(_secretProtector, row, new MsSavedDraftContent
        {
            Draft = MsSavedDrafts.WithoutUploadUrl(content.SubmissionIsPending ? content.Document : evaluation.Context.SavedDraft),
            Source = content.SubmissionIsPending ? evaluation.Context.SavedDraft : null,
            Files = [.. evaluation.Context.DraftFiles.Where(f => f.EntryName != null)],
        });

        await _savedDraftRepository.AddAsync(row, cancellationToken);
        await context.EndStepAsync(step, StoreJobStepStatus.Succeeded, $"Saved draft {row.Id}.", cancellationToken);

        return row;
    }

    /// <summary>
    /// Runs the steps that are still open: delete, create, write, upload.
    /// </summary>
    private async Task<string> RecreateDraftAsync(IStoreJobContext context, string secret, MsProductContext product, MsChangeInputDto change, MsSavedDraft saved, CancellationToken cancellationToken)
    {
        if (saved.State == MsSavedDraftState.Completed)
            return $"draft {saved.NewSubmissionId} created again.";

        var content = MsSavedDrafts.Open(_secretProtector, saved);
        var files = content.Files.Select(f => (f.EntryName, f.ObjectKey)).Distinct().ToList();
        string zipPath = null;

        try
        {
            // Built before the deletion: a file that cannot be read stops the job while the old draft still exists.
            if (files.Count > 0)
                zipPath = await BuildZipAsync(context, files, cancellationToken);

            if (saved.State == MsSavedDraftState.Saved)
                await DeleteOldDraftAsync(context, secret, product, change, saved, content.Draft, cancellationToken);

            var owner = MsJobSupport.Ref(saved.Target, product.ProductId, change.FlightId, change.AddonStoreId);
            var document = saved.State == MsSavedDraftState.Deleted
                ? await CreateNewDraftAsync(context, secret, product, change, saved, owner, cancellationToken)
                : await _microsoftStoreClient.GetSubmissionAsync(secret, owner.WithSubmission(saved.NewSubmissionId), cancellationToken);

            MsSubmissionJson.WritePublishImmediately(document);
            MsDraftCarryOver.Write(document, content.Source ?? content.Draft, saved.Target, change.Recreate ?? new MsRecreateDraftDto(), content.Files);

            var stored = await SendDraftAsync(context, secret, product, change, owner, saved.NewSubmissionId, document, cancellationToken);

            await MoveToAsync(saved, MsSavedDraftState.Updated);

            if (zipPath != null)
                await UploadZipAsync(context, MsSubmissionJson.String(stored, "fileUploadUrl") ?? MsSubmissionJson.String(document, "fileUploadUrl"), zipPath, cancellationToken);

            await MoveToAsync(saved, MsSavedDraftState.Completed);

            // The re-creation this one continued is finished with it.
            if (change.Recreate?.SavedDraftId is { } sourceId)
                await _savedDraftRepository.ExecuteUpdateAsync(d => d.Id == sourceId && d.OrganizationId == context.OrganizationId,
                                                               new SetPropertyBuilder<MsSavedDraft>().SetPropertyValue(d => d.State, MsSavedDraftState.Completed),
                                                               CancellationToken.None);

            return $"draft {saved.OldSubmissionId ?? "(none)"} deleted, draft {saved.NewSubmissionId} created ({files.Count} files).";
        }
        catch (StoreJobException ex) when (saved.State != MsSavedDraftState.Saved)
        {
            var message = $"{ex.Message} The old draft is deleted; its content is kept as saved draft {saved.Id}. If the job does not succeed on a retry, plan the draft re-creation again to continue from it.";

            throw ex is StoreCallException call ? new StoreCallException(message, call.StatusCode, call.Transient) : new StoreJobException(message, ex.Transient, ex);
        }
        finally
        {
            if (zipPath != null)
                File.Delete(zipPath);
        }
    }

    private async Task DeleteOldDraftAsync(IStoreJobContext context, string secret, MsProductContext product, MsChangeInputDto change, MsSavedDraft saved, JsonObject draft, CancellationToken cancellationToken)
    {
        if (saved.OldSubmissionId != null)
        {
            // Read again: building the ZIP takes time, and a former attempt may have deleted the draft already.
            var current = await ReadOwnerAsync(secret, product, saved, cancellationToken);
            var exists = current.SubmissionIsPending && current.SubmissionId == saved.OldSubmissionId;

            if (exists && (current.SubmissionStatus != MsSubmissionStatus.PendingCommit || current.ContentHash != MsSubmissionJson.ContentHash(draft)))
                throw new StoreJobException("The draft changed after the plan was approved; nothing was deleted. Plan again.", transient: false);

            await DeleteDraftAsync(context, secret, product, change, saved.OldSubmissionId, callStore: exists, cancellationToken);
        }

        await MoveToAsync(saved, MsSavedDraftState.Deleted);
    }

    /// <summary>
    /// Creates the new draft and notes its id. When a former attempt created it but stopped before noting the id, that draft
    /// is recognized as an untouched copy of the published submission and used.
    /// </summary>
    private async Task<JsonObject> CreateNewDraftAsync(IStoreJobContext context, string secret, MsProductContext product, MsChangeInputDto change, MsSavedDraft saved, MsSubmissionRef owner, CancellationToken cancellationToken)
    {
        var step = await context.BeginStepAsync("submission.create", StepDirection.Outbound, cancellationToken: cancellationToken);
        var current = await ReadOwnerAsync(secret, product, saved, cancellationToken);
        JsonObject document = null;

        if (!current.SubmissionIsPending)
        {
            try
            {
                // Not cancelled by a host shutdown, so the new draft's id can be noted.
                document = await _microsoftStoreClient.CreateSubmissionAsync(secret, owner, CancellationToken.None);
            }
            catch (StoreCallException ex) when (ex.StatusCode == 409)
            {
                // The answer of an earlier call of this request may have been lost after Partner Center made the draft.
                current = await ReadOwnerAsync(secret, product, saved, cancellationToken);

                // The deletion may not have settled yet; tried again with the job.
                if (!current.SubmissionIsPending)
                    throw new StoreCallException(ex.Message, 409, transient: true);
            }
        }

        if (document == null)
        {
            if (current.SubmissionStatus != MsSubmissionStatus.PendingCommit || !MsDraftCarryOver.IsUntouchedCopy(current.Document, current.PublishedDocument))
                throw new StoreJobException(_anotherDraft, transient: false);

            document = current.Document;
        }

        saved.NewSubmissionId = MsSubmissionJson.String(document, "id") ?? throw new StoreJobException("The new submission has no id.", transient: false);

        await MoveToAsync(saved, MsSavedDraftState.Created);
        await SaveDraftAsync(context.OrganizationId, product, change, saved.Target, saved.NewSubmissionId, document, CancellationToken.None);
        await context.EndStepAsync(step, StoreJobStepStatus.Succeeded, saved.NewSubmissionId, CancellationToken.None);

        return document;
    }

    private Task<MsContentDto> ReadOwnerAsync(string secret, MsProductContext product, MsSavedDraft saved, CancellationToken cancellationToken)
        => MsContentReader.ReadAsync(_microsoftStoreClient,
                                     secret,
                                     new MsContentReader.Request
                                     {
                                         Kind = product.Kind,
                                         ProductId = product.ProductId,
                                         Target = saved.Target,
                                         FlightId = saved.FlightId,
                                         AddonStoreId = saved.AddonStoreId,
                                         WithPublished = true,
                                     },
                                     cancellationToken);

    /// <summary>
    /// Notes a finished step. Not cancelled by a host shutdown: the store already changed.
    /// </summary>
    private Task MoveToAsync(MsSavedDraft saved, MsSavedDraftState state)
    {
        saved.State = state;

        return _savedDraftRepository.UpdateAsync(saved, CancellationToken.None, d => d.State, d => d.NewSubmissionId);
    }
}
