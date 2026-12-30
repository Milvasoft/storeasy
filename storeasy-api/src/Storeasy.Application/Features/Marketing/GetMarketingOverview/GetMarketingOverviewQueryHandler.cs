using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.GetMarketingOverview;

/// <summary>
/// Handles <see cref="GetMarketingOverviewQuery"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record GetMarketingOverviewQueryHandler(IMarketingService MarketingService) : IInterceptable, IQueryHandler<GetMarketingOverviewQuery, MarketingOverviewDto>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<MarketingOverviewDto>> Handle(GetMarketingOverviewQuery request, CancellationToken cancellationToken)
        => _marketingService.GetOverviewAsync(request.OrganizationId, request.From, request.To, request.Days, cancellationToken);
}
