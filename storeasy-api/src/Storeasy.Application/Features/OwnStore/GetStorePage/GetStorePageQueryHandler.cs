using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.GetStorePage;

/// <summary>
/// Handles <see cref="GetStorePageQuery"/>.
/// </summary>
/// <param name="StorefrontPageService"></param>
public record GetStorePageQueryHandler(IStorefrontPageService StorefrontPageService) : IInterceptable, IQueryHandler<GetStorePageQuery, StorefrontPageDto>
{
    private readonly IStorefrontPageService _storefrontPageService = StorefrontPageService;

    /// <inheritdoc/>
    public Task<Response<StorefrontPageDto>> Handle(GetStorePageQuery request, CancellationToken cancellationToken)
        => _storefrontPageService.GetPageAsync(request.Store, cancellationToken);
}
