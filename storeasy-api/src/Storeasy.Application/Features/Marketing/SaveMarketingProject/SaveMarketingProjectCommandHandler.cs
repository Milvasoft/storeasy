using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.SaveMarketingProject;

/// <summary>
/// Handles <see cref="SaveMarketingProjectCommand"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record SaveMarketingProjectCommandHandler(IMarketingService MarketingService) : IInterceptable, ICommandHandler<SaveMarketingProjectCommand, MarketingProjectNameDto>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<MarketingProjectNameDto>> Handle(SaveMarketingProjectCommand request, CancellationToken cancellationToken)
        => _marketingService.SaveProjectAsync(request.OrganizationId, request.ProjectId, request.Name, request.Parts, cancellationToken);
}
