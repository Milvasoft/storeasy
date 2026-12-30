using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.GetMarketingSources;

/// <summary>
/// Handles <see cref="GetMarketingSourcesQuery"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record GetMarketingSourcesQueryHandler(IMarketingService MarketingService) : IInterceptable, IQueryHandler<GetMarketingSourcesQuery, MarketingSourcesDto>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<MarketingSourcesDto>> Handle(GetMarketingSourcesQuery request, CancellationToken cancellationToken)
        => _marketingService.GetSourcesAsync(request.OrganizationId, cancellationToken);
}
