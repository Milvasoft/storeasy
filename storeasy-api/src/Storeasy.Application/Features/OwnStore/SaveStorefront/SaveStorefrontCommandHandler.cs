using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.SaveStorefront;

/// <summary>
/// Handles <see cref="SaveStorefrontCommand"/>.
/// </summary>
/// <param name="StorefrontService"></param>
public record SaveStorefrontCommandHandler(IStorefrontService StorefrontService) : IInterceptable, ICommandHandler<SaveStorefrontCommand, StorefrontDto>
{
    private readonly IStorefrontService _storefrontService = StorefrontService;

    /// <inheritdoc/>
    public Task<Response<StorefrontDto>> Handle(SaveStorefrontCommand request, CancellationToken cancellationToken)
        => _storefrontService.SaveAsync(request.OrganizationId, request.Slug, request.Title, request.Description, request.IsOpen, cancellationToken);
}
