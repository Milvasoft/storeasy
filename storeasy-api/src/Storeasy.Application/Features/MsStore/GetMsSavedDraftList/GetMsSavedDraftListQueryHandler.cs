using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.MsStoreDtos;
using Storeasy.Domain.MsStore;

namespace Storeasy.Application.Features.MsStore.GetMsSavedDraftList;

/// <summary>
/// Handles <see cref="GetMsSavedDraftListQuery"/>. A record of another organization or another store is reported as not found.
/// </summary>
/// <param name="productRepository"></param>
/// <param name="savedDraftRepository"></param>
public class GetMsSavedDraftListQueryHandler(IStoreasyRepositoryBase<MsProduct> productRepository, IStoreasyRepositoryBase<MsSavedDraft> savedDraftRepository) : IInterceptable, IQueryHandler<GetMsSavedDraftListQuery, List<MsSavedDraftDto>>
{
    private readonly IStoreasyRepositoryBase<MsProduct> _productRepository = productRepository;
    private readonly IStoreasyRepositoryBase<MsSavedDraft> _savedDraftRepository = savedDraftRepository;

    /// <inheritdoc/>
    public async Task<Response<List<MsSavedDraftDto>>> Handle(GetMsSavedDraftListQuery request, CancellationToken cancellationToken)
    {
        if (!await _productRepository.MsProductExistsAsync(request.OrganizationId, request.StoreAppId, cancellationToken))
            return Response<List<MsSavedDraftDto>>.Error(null, MessageKey.StoreAppNotFound);

        var items = await _savedDraftRepository.GetAllAsync(x => x.StoreAppId == request.StoreAppId && x.OrganizationId == request.OrganizationId,
                                                            projection: MsSavedDraftDto.Projection,
                                                            cancellationToken: cancellationToken);

        return Response<List<MsSavedDraftDto>>.Success([.. items.OrderByDescending(d => d.Id)]);
    }
}
