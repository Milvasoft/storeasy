using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.RemoveRevenueCatConnection;

/// <summary>
/// Handles <see cref="RemoveRevenueCatConnectionCommand"/>.
/// </summary>
/// <param name="RevenueService"></param>
public record RemoveRevenueCatConnectionCommandHandler(IRevenueService RevenueService) : IInterceptable, ICommandHandler<RemoveRevenueCatConnectionCommand, int>
{
    private readonly IRevenueService _revenueService = RevenueService;

    /// <inheritdoc/>
    public Task<Response<int>> Handle(RemoveRevenueCatConnectionCommand request, CancellationToken cancellationToken)
        => _revenueService.RemoveRevenueCatAsync(request.OrganizationId, request.ConnectionId, cancellationToken);
}
