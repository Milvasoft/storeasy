using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.GetMarketingProjects;

/// <summary>
/// Handles <see cref="GetMarketingProjectsQuery"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record GetMarketingProjectsQueryHandler(IMarketingService MarketingService) : IInterceptable, IQueryHandler<GetMarketingProjectsQuery, MarketingProjectsDto>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<MarketingProjectsDto>> Handle(GetMarketingProjectsQuery request, CancellationToken cancellationToken)
        => _marketingService.GetProjectsAsync(request.OrganizationId, cancellationToken);
}
