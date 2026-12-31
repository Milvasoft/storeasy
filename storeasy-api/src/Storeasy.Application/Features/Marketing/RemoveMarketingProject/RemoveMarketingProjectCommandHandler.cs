using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;

namespace Storeasy.Application.Features.Marketing.RemoveMarketingProject;

/// <summary>
/// Handles <see cref="RemoveMarketingProjectCommand"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record RemoveMarketingProjectCommandHandler(IMarketingService MarketingService) : IInterceptable, ICommandHandler<RemoveMarketingProjectCommand, int>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<int>> Handle(RemoveMarketingProjectCommand request, CancellationToken cancellationToken)
        => _marketingService.RemoveProjectAsync(request.OrganizationId, request.ProjectId, cancellationToken);
}
