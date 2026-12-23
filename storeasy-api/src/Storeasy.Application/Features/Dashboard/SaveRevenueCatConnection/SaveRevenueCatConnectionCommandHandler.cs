using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.SaveRevenueCatConnection;

/// <summary>
/// Handles <see cref="SaveRevenueCatConnectionCommand"/>.
/// </summary>
/// <param name="RevenueService"></param>
public record SaveRevenueCatConnectionCommandHandler(IRevenueService RevenueService) : IInterceptable, ICommandHandler<SaveRevenueCatConnectionCommand, RevenueCatConnectionDto>
{
    private readonly IRevenueService _revenueService = RevenueService;

    /// <inheritdoc/>
    public Task<Response<RevenueCatConnectionDto>> Handle(SaveRevenueCatConnectionCommand request, CancellationToken cancellationToken)
        => _revenueService.SaveRevenueCatAsync(request.OrganizationId, request.ConnectionId, request.Name, request.Key, cancellationToken);
}
