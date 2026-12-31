using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.UpdateStorefrontRelease;

/// <summary>
/// Handles <see cref="UpdateStorefrontReleaseCommand"/>.
/// </summary>
/// <param name="StorefrontService"></param>
public record UpdateStorefrontReleaseCommandHandler(IStorefrontService StorefrontService) : IInterceptable, ICommandHandler<UpdateStorefrontReleaseCommand, StorefrontReleaseDto>
{
    private readonly IStorefrontService _storefrontService = StorefrontService;

    /// <inheritdoc/>
    public Task<Response<StorefrontReleaseDto>> Handle(UpdateStorefrontReleaseCommand request, CancellationToken cancellationToken)
        => _storefrontService.UpdateReleaseAsync(request.OrganizationId, request.ReleaseId, request.Notes, request.MakeCurrent, cancellationToken);
}
