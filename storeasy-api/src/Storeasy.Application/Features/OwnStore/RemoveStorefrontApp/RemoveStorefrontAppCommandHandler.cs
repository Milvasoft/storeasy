using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.RemoveStorefrontApp;

/// <summary>
/// Handles <see cref="RemoveStorefrontAppCommand"/>.
/// </summary>
/// <param name="StorefrontService"></param>
public record RemoveStorefrontAppCommandHandler(IStorefrontService StorefrontService) : IInterceptable, ICommandHandler<RemoveStorefrontAppCommand, int>
{
    private readonly IStorefrontService _storefrontService = StorefrontService;

    /// <inheritdoc/>
    public Task<Response<int>> Handle(RemoveStorefrontAppCommand request, CancellationToken cancellationToken)
        => _storefrontService.RemoveAppAsync(request.OrganizationId, request.StorefrontAppId, cancellationToken);
}
