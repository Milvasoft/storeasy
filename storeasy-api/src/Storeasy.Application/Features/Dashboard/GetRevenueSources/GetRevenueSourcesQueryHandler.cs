using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.GetRevenueSources;

/// <summary>
/// Handles <see cref="GetRevenueSourcesQuery"/>.
/// </summary>
/// <param name="RevenueService"></param>
public record GetRevenueSourcesQueryHandler(IRevenueService RevenueService) : IInterceptable, IQueryHandler<GetRevenueSourcesQuery, RevenueSourcesDto>
{
    private readonly IRevenueService _revenueService = RevenueService;

    /// <inheritdoc/>
    public Task<Response<RevenueSourcesDto>> Handle(GetRevenueSourcesQuery request, CancellationToken cancellationToken)
        => _revenueService.GetSourcesAsync(request.OrganizationId, cancellationToken);
}
