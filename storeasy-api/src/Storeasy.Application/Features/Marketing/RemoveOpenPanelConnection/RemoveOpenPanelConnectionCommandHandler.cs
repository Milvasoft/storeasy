using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;

namespace Storeasy.Application.Features.Marketing.RemoveOpenPanelConnection;

/// <summary>
/// Handles <see cref="RemoveOpenPanelConnectionCommand"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record RemoveOpenPanelConnectionCommandHandler(IMarketingService MarketingService) : IInterceptable, ICommandHandler<RemoveOpenPanelConnectionCommand, int>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<int>> Handle(RemoveOpenPanelConnectionCommand request, CancellationToken cancellationToken)
        => _marketingService.RemoveConnectionAsync(request.OrganizationId, cancellationToken);
}
