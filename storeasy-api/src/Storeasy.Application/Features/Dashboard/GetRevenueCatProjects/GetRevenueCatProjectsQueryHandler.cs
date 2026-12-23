using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.GetRevenueCatProjects;

/// <summary>
/// Handles <see cref="GetRevenueCatProjectsQuery"/>.
/// </summary>
/// <param name="RevenueService"></param>
public record GetRevenueCatProjectsQueryHandler(IRevenueService RevenueService) : IInterceptable, IQueryHandler<GetRevenueCatProjectsQuery, List<RevenueCatProjectDto>>
{
    private readonly IRevenueService _revenueService = RevenueService;

    /// <inheritdoc/>
    public Task<Response<List<RevenueCatProjectDto>>> Handle(GetRevenueCatProjectsQuery request, CancellationToken cancellationToken)
        => _revenueService.ListRevenueCatProjectsAsync(request.OrganizationId, request.ConnectionId, cancellationToken);
}
