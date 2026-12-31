using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.SaveOpenPanelConnection;

/// <summary>
/// Handles <see cref="SaveOpenPanelConnectionCommand"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record SaveOpenPanelConnectionCommandHandler(IMarketingService MarketingService) : IInterceptable, ICommandHandler<SaveOpenPanelConnectionCommand, OpenPanelConnectionDto>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<OpenPanelConnectionDto>> Handle(SaveOpenPanelConnectionCommand request, CancellationToken cancellationToken)
        => _marketingService.SaveConnectionAsync(request.OrganizationId, request.BaseUrl, request.ClientId, request.ClientSecret, request.FollowProjects, cancellationToken);
}
