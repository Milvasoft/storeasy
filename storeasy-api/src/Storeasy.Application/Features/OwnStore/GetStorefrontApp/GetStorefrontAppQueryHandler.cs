using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.GetStorefrontApp;

/// <summary>
/// Handles <see cref="GetStorefrontAppQuery"/>.
/// </summary>
/// <param name="StorefrontService"></param>
public record GetStorefrontAppQueryHandler(IStorefrontService StorefrontService) : IInterceptable, IQueryHandler<GetStorefrontAppQuery, StorefrontAppDetailDto>
{
    private readonly IStorefrontService _storefrontService = StorefrontService;

    /// <inheritdoc/>
    public Task<Response<StorefrontAppDetailDto>> Handle(GetStorefrontAppQuery request, CancellationToken cancellationToken)
        => _storefrontService.GetAppAsync(request.OrganizationId, request.StorefrontAppId, cancellationToken);
}
