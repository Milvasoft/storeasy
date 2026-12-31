using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.PublishStorefrontRelease;

/// <summary>
/// Handles <see cref="PublishStorefrontReleaseCommand"/>.
/// </summary>
/// <param name="StorefrontService"></param>
public record PublishStorefrontReleaseCommandHandler(IStorefrontService StorefrontService) : IInterceptable, ICommandHandler<PublishStorefrontReleaseCommand, StorefrontReleaseDto>
{
    private readonly IStorefrontService _storefrontService = StorefrontService;

    /// <inheritdoc/>
    public Task<Response<StorefrontReleaseDto>> Handle(PublishStorefrontReleaseCommand request, CancellationToken cancellationToken)
        => _storefrontService.PublishAsync(request.OrganizationId, request.StorefrontAppId, request.SessionId, request.Notes, cancellationToken);
}
