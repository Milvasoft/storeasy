using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;

namespace Storeasy.Application.Features.Marketing.RemoveMarketingSite;

/// <summary>
/// Handles <see cref="RemoveMarketingSiteCommand"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record RemoveMarketingSiteCommandHandler(IMarketingService MarketingService) : IInterceptable, ICommandHandler<RemoveMarketingSiteCommand, int>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<int>> Handle(RemoveMarketingSiteCommand request, CancellationToken cancellationToken)
        => _marketingService.RemoveSiteAsync(request.OrganizationId, request.SiteId, cancellationToken);
}
