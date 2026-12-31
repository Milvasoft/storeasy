using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.DownloadStoreApp;

/// <summary>
/// Handles <see cref="DownloadStoreAppCommand"/>.
/// </summary>
/// <param name="StorefrontPageService"></param>
public record DownloadStoreAppCommandHandler(IStorefrontPageService StorefrontPageService) : IInterceptable, ICommandHandler<DownloadStoreAppCommand, StorefrontDownloadDto>
{
    private readonly IStorefrontPageService _storefrontPageService = StorefrontPageService;

    /// <inheritdoc/>
    public Task<Response<StorefrontDownloadDto>> Handle(DownloadStoreAppCommand request, CancellationToken cancellationToken)
        => _storefrontPageService.DownloadAsync(request.Store, request.App, request.Key, cancellationToken);
}
