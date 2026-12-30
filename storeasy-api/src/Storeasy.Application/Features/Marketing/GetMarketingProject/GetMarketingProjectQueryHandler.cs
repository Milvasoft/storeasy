using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.GetMarketingProject;

/// <summary>
/// Handles <see cref="GetMarketingProjectQuery"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record GetMarketingProjectQueryHandler(IMarketingService MarketingService) : IInterceptable, IQueryHandler<GetMarketingProjectQuery, MarketingProjectDetailDto>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<MarketingProjectDetailDto>> Handle(GetMarketingProjectQuery request, CancellationToken cancellationToken)
        => _marketingService.GetProjectAsync(request.OrganizationId, request.AppId, request.SiteId, request.From, request.To, request.Days, cancellationToken);
}
