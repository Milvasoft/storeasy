using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.SaveMarketingSite;

/// <summary>
/// Handles <see cref="SaveMarketingSiteCommand"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record SaveMarketingSiteCommandHandler(IMarketingService MarketingService) : IInterceptable, ICommandHandler<SaveMarketingSiteCommand, MarketingSiteDto>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<MarketingSiteDto>> Handle(SaveMarketingSiteCommand request, CancellationToken cancellationToken)
        => _marketingService.SaveSiteAsync(request.OrganizationId, request.SiteId, request.AppId, request.Name, request.Url, request.ProjectId, cancellationToken);
}
