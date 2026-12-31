using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StoreMetricDtos;
using Storeasy.Domain.Apps;

namespace Storeasy.Application.Features.StoreMetrics.GetDownloadTotals;

/// <summary>
/// Handles <see cref="GetDownloadTotalsQuery"/>. An app of another organization answers 404.
/// </summary>
/// <param name="AppRepository"></param>
/// <param name="TotalsQuery"></param>
public record GetDownloadTotalsQueryHandler(IStoreasyRepositoryBase<App> AppRepository, IDownloadTotalsQuery TotalsQuery) : IInterceptable, IQueryHandler<GetDownloadTotalsQuery, DownloadTotalsDto>
{
    private readonly IStoreasyRepositoryBase<App> _appRepository = AppRepository;
    private readonly IDownloadTotalsQuery _totalsQuery = TotalsQuery;

    /// <inheritdoc/>
    public async Task<Response<DownloadTotalsDto>> Handle(GetDownloadTotalsQuery request, CancellationToken cancellationToken)
    {
        if (request.AppId.HasValue)
        {
            var app = await _appRepository.GetFirstOrDefaultAsync(a => a.Id == request.AppId && a.OrganizationId == request.OrganizationId && !a.IsDeleted,
                                                                  projection: a => new App { Id = a.Id },
                                                                  cancellationToken: cancellationToken);

            if (app == null)
                return Response<DownloadTotalsDto>.Error(null, MessageKey.AppNotFound);
        }

        return Response<DownloadTotalsDto>.Success(await _totalsQuery.GetAsync(request.OrganizationId, request.AppId, cancellationToken));
    }
}
