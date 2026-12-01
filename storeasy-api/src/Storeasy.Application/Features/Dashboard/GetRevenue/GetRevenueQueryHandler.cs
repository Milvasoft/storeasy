using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.GetRevenue;

/// <summary>
/// Handles <see cref="GetRevenueQuery"/>.
/// </summary>
/// <param name="RevenueService"></param>
public record GetRevenueQueryHandler(IRevenueService RevenueService) : IInterceptable, IQueryHandler<GetRevenueQuery, RevenueReportDto>
{
    private readonly IRevenueService _revenueService = RevenueService;

    /// <inheritdoc/>
    public Task<Response<RevenueReportDto>> Handle(GetRevenueQuery request, CancellationToken cancellationToken)
        => _revenueService.GetRevenueAsync(new RevenueFilter { OrganizationId = request.OrganizationId, AppId = request.AppId, Store = request.Store, Country = request.Country, ProductType = request.ProductType, From = request.From, To = request.To, Days = request.Days }, cancellationToken);
}
