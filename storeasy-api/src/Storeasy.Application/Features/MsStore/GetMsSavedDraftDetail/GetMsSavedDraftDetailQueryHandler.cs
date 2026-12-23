using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.MsStoreDtos;
using Storeasy.Application.Utils.MsStore;
using Storeasy.Domain.MsStore;

namespace Storeasy.Application.Features.MsStore.GetMsSavedDraftDetail;

/// <summary>
/// Handles <see cref="GetMsSavedDraftDetailQuery"/>. A saved draft of another organization is reported as not found.
/// </summary>
/// <param name="savedDraftRepository"></param>
/// <param name="secretProtector"></param>
public class GetMsSavedDraftDetailQueryHandler(IStoreasyRepositoryBase<MsSavedDraft> savedDraftRepository, ISecretProtector secretProtector) : IInterceptable, IQueryHandler<GetMsSavedDraftDetailQuery, MsSavedDraftDetailDto>
{
    private static readonly System.Text.Json.JsonSerializerOptions _indented = new() { WriteIndented = true };

    private readonly IStoreasyRepositoryBase<MsSavedDraft> _savedDraftRepository = savedDraftRepository;
    private readonly ISecretProtector _secretProtector = secretProtector;

    /// <inheritdoc/>
    public async Task<Response<MsSavedDraftDetailDto>> Handle(GetMsSavedDraftDetailQuery request, CancellationToken cancellationToken)
    {
        var saved = await _savedDraftRepository.GetFirstOrDefaultAsync(d => d.Id == request.SavedDraftId && d.OrganizationId == request.OrganizationId,
                                                                       projection: d => new MsSavedDraft
                                                                       {
                                                                           Id = d.Id,
                                                                           OrganizationId = d.OrganizationId,
                                                                           Target = d.Target,
                                                                           OldSubmissionId = d.OldSubmissionId,
                                                                           EncryptedContent = d.EncryptedContent,
                                                                           EncryptedDataKey = d.EncryptedDataKey,
                                                                           KeyVersion = d.KeyVersion,
                                                                       },
                                                                       cancellationToken: cancellationToken);

        if (saved == null)
            return Response<MsSavedDraftDetailDto>.Error(null, MessageKey.MsSavedDraftNotFound);

        var draft = MsSavedDrafts.Open(_secretProtector, saved).Draft;
        var content = new MsContentDto { Target = saved.Target, SubmissionId = saved.OldSubmissionId };

        MsContentReader.Fill(content, draft, saved.Target);

        return Response<MsSavedDraftDetailDto>.Success(new MsSavedDraftDetailDto { Id = saved.Id, Content = content, Json = draft.ToJsonString(_indented) });
    }
}
