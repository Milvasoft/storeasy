using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.SaveStorefrontApp;

/// <summary>
/// Handles <see cref="SaveStorefrontAppCommand"/>.
/// </summary>
/// <param name="StorefrontService"></param>
public record SaveStorefrontAppCommandHandler(IStorefrontService StorefrontService) : IInterceptable, ICommandHandler<SaveStorefrontAppCommand, StorefrontAppDto>
{
    private readonly IStorefrontService _storefrontService = StorefrontService;

    /// <inheritdoc/>
    public Task<Response<StorefrontAppDto>> Handle(SaveStorefrontAppCommand request, CancellationToken cancellationToken)
        => _storefrontService.SaveAppAsync(request.OrganizationId,
                                          new StorefrontAppInput(request.StorefrontAppId, request.AppId, request.Name, request.Summary, request.Description, request.Visibility, request.IconAssetId, request.RemoveIcon, request.ScreenshotAssetIds),
                                          cancellationToken);
}
