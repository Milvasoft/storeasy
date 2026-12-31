using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Interfaces;

/// <summary>
/// The organization's own store as its managers use it (docs/own-store.md).
/// </summary>
public interface IStorefrontService
{
    /// <summary>The store and its apps.</summary>
    Task<Response<StorefrontOverviewDto>> GetOverviewAsync(int organizationId, CancellationToken cancellationToken);

    /// <summary>Creates the store or changes it.</summary>
    Task<Response<StorefrontDto>> SaveAsync(int organizationId, string slug, string title, string description, bool isOpen, CancellationToken cancellationToken);

    /// <summary>An app of the store with its releases and the packages that can be published.</summary>
    Task<Response<StorefrontAppDetailDto>> GetAppAsync(int organizationId, int storefrontAppId, CancellationToken cancellationToken);

    /// <summary>Adds an app to the store (creating the storeasy app when it has none) or changes its page.</summary>
    Task<Response<StorefrontAppDto>> SaveAppAsync(int organizationId, StorefrontAppInput input, CancellationToken cancellationToken);

    /// <summary>Replaces the key in the link of an app; the old link stops working.</summary>
    Task<Response<StorefrontAppDto>> RenewShareKeyAsync(int organizationId, int storefrontAppId, CancellationToken cancellationToken);

    /// <summary>Removes an app and its releases from the store; the storeasy app stays.</summary>
    Task<Response<int>> RemoveAppAsync(int organizationId, int storefrontAppId, CancellationToken cancellationToken);

    /// <summary>Publishes an uploaded APK as the app's current release.</summary>
    Task<Response<StorefrontReleaseDto>> PublishAsync(int organizationId, int storefrontAppId, long sessionId, string notes, CancellationToken cancellationToken);

    /// <summary>Changes the notes of a release, or offers it for download again.</summary>
    Task<Response<StorefrontReleaseDto>> UpdateReleaseAsync(int organizationId, int releaseId, string notes, bool makeCurrent, CancellationToken cancellationToken);

    /// <summary>Removes a release; without a current one the app leaves the store page.</summary>
    Task<Response<int>> RemoveReleaseAsync(int organizationId, int releaseId, CancellationToken cancellationToken);
}

/// <summary>
/// What a member fills in for an app of the own store.
/// </summary>
/// <param name="StorefrontAppId">App of the store to change; null adds one.</param>
/// <param name="AppId">The storeasy app to add; null creates one named <paramref name="Name"/>.</param>
/// <param name="Name">Name on the page.</param>
/// <param name="Summary">One line under the name.</param>
/// <param name="Description">Description.</param>
/// <param name="Visibility">Who finds it.</param>
/// <param name="IconAssetId">Uploaded icon; null keeps the one there is.</param>
/// <param name="RemoveIcon">True goes back to the icon of the app's store record.</param>
/// <param name="ScreenshotAssetIds">Screenshots in their order; null keeps the ones there are.</param>
public sealed record StorefrontAppInput(int? StorefrontAppId, int? AppId, string Name, string Summary, string Description, StorefrontVisibility Visibility, long? IconAssetId, bool RemoveIcon, List<long> ScreenshotAssetIds);
