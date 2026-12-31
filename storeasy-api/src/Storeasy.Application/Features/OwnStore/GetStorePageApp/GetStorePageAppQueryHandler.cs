using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.GetStorePageApp;

/// <summary>
/// Handles <see cref="GetStorePageAppQuery"/>.
/// </summary>
/// <param name="StorefrontPageService"></param>
public record GetStorePageAppQueryHandler(IStorefrontPageService StorefrontPageService) : IInterceptable, IQueryHandler<GetStorePageAppQuery, StorefrontPageAppDetailDto>
{
    private readonly IStorefrontPageService _storefrontPageService = StorefrontPageService;

    /// <inheritdoc/>
    public Task<Response<StorefrontPageAppDetailDto>> Handle(GetStorePageAppQuery request, CancellationToken cancellationToken)
        => _storefrontPageService.GetAppAsync(request.Store, request.App, request.Key, cancellationToken);
}
