using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.SyncRevenue;

/// <summary>
/// Handles <see cref="SyncRevenueCommand"/>.
/// </summary>
/// <param name="RevenueService"></param>
public record SyncRevenueCommandHandler(IRevenueService RevenueService) : IInterceptable, ICommandHandler<SyncRevenueCommand, List<long>>
{
    private readonly IRevenueService _revenueService = RevenueService;

    /// <inheritdoc/>
    public Task<Response<List<long>>> Handle(SyncRevenueCommand request, CancellationToken cancellationToken)
        => _revenueService.QueueAsync(request.OrganizationId, cancellationToken);
}
