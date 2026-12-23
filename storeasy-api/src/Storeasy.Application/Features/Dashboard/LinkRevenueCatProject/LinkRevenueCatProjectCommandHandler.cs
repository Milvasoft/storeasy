using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.LinkRevenueCatProject;

/// <summary>
/// Handles <see cref="LinkRevenueCatProjectCommand"/>.
/// </summary>
/// <param name="RevenueService"></param>
public record LinkRevenueCatProjectCommandHandler(IRevenueService RevenueService) : IInterceptable, ICommandHandler<LinkRevenueCatProjectCommand, RevenueCatProjectDto>
{
    private readonly IRevenueService _revenueService = RevenueService;

    /// <inheritdoc/>
    public Task<Response<RevenueCatProjectDto>> Handle(LinkRevenueCatProjectCommand request, CancellationToken cancellationToken)
        => _revenueService.LinkRevenueCatProjectAsync(request.OrganizationId, request.AppId, request.ProjectId, request.ConnectionId, cancellationToken);
}
