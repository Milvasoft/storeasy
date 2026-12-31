using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.RenewStorefrontLink;

/// <summary>
/// Handles <see cref="RenewStorefrontLinkCommand"/>.
/// </summary>
/// <param name="StorefrontService"></param>
public record RenewStorefrontLinkCommandHandler(IStorefrontService StorefrontService) : IInterceptable, ICommandHandler<RenewStorefrontLinkCommand, StorefrontAppDto>
{
    private readonly IStorefrontService _storefrontService = StorefrontService;

    /// <inheritdoc/>
    public Task<Response<StorefrontAppDto>> Handle(RenewStorefrontLinkCommand request, CancellationToken cancellationToken)
        => _storefrontService.RenewShareKeyAsync(request.OrganizationId, request.StorefrontAppId, cancellationToken);
}
