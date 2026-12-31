using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.RemoveStorefrontRelease;

/// <summary>
/// Handles <see cref="RemoveStorefrontReleaseCommand"/>.
/// </summary>
/// <param name="StorefrontService"></param>
public record RemoveStorefrontReleaseCommandHandler(IStorefrontService StorefrontService) : IInterceptable, ICommandHandler<RemoveStorefrontReleaseCommand, int>
{
    private readonly IStorefrontService _storefrontService = StorefrontService;

    /// <inheritdoc/>
    public Task<Response<int>> Handle(RemoveStorefrontReleaseCommand request, CancellationToken cancellationToken)
        => _storefrontService.RemoveReleaseAsync(request.OrganizationId, request.ReleaseId, cancellationToken);
}
