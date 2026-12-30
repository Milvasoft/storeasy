using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.GetOpenPanelProjects;

/// <summary>
/// Handles <see cref="GetOpenPanelProjectsQuery"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record GetOpenPanelProjectsQueryHandler(IMarketingService MarketingService) : IInterceptable, IQueryHandler<GetOpenPanelProjectsQuery, List<OpenPanelProjectDto>>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<List<OpenPanelProjectDto>>> Handle(GetOpenPanelProjectsQuery request, CancellationToken cancellationToken)
        => _marketingService.ListProjectsAsync(request.OrganizationId, cancellationToken);
}
