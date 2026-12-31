using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.GetStorefront;

/// <summary>
/// Handles <see cref="GetStorefrontQuery"/>.
/// </summary>
/// <param name="StorefrontService"></param>
public record GetStorefrontQueryHandler(IStorefrontService StorefrontService) : IInterceptable, IQueryHandler<GetStorefrontQuery, StorefrontOverviewDto>
{
    private readonly IStorefrontService _storefrontService = StorefrontService;

    /// <inheritdoc/>
    public Task<Response<StorefrontOverviewDto>> Handle(GetStorefrontQuery request, CancellationToken cancellationToken)
        => _storefrontService.GetOverviewAsync(request.OrganizationId, cancellationToken);
}
