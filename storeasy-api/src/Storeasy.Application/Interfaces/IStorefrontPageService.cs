using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Interfaces;

/// <summary>
/// The pages of the own stores people open (docs/own-store.md). Whatever a reader may not see answers as if it did not
/// exist.
/// </summary>
public interface IStorefrontPageService
{
    /// <summary>The store page.</summary>
    Task<Response<StorefrontPageDto>> GetPageAsync(string store, CancellationToken cancellationToken);

    /// <summary>The page of an app.</summary>
    Task<Response<StorefrontPageAppDetailDto>> GetAppAsync(string store, string app, string key, CancellationToken cancellationToken);

    /// <summary>A download address of the app's current release; counts the download.</summary>
    Task<Response<StorefrontDownloadDto>> DownloadAsync(string store, string app, string key, CancellationToken cancellationToken);
}
