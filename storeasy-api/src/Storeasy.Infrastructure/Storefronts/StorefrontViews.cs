using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Extensions;
using Storeasy.Domain.Assets;
using Storeasy.Domain.Intake;
using Storeasy.Domain.Storefronts;
using System.Linq.Expressions;

namespace Storeasy.Infrastructure.Storefronts;

/// <summary>
/// What the management and the public pages of the own store read the same way.
/// </summary>
internal static class StorefrontViews
{
    /// <summary>
    /// A release with what its file is.
    /// </summary>
    public static readonly Expression<Func<StorefrontRelease, StorefrontRelease>> Release = r => new StorefrontRelease
    {
        Id = r.Id,
        OrganizationId = r.OrganizationId,
        StorefrontAppId = r.StorefrontAppId,
        ArtifactSessionId = r.ArtifactSessionId,
        VersionName = r.VersionName,
        VersionCode = r.VersionCode,
        MinSdk = r.MinSdk,
        Signers = r.Signers,
        Notes = r.Notes,
        PublishedDate = r.PublishedDate,
        PublishedByUserName = r.PublishedByUserName,
        ArtifactSession = new ArtifactSession { Id = r.ArtifactSession.Id, Size = r.ArtifactSession.Size, Sha256 = r.ArtifactSession.Sha256, ObjectKey = r.ArtifactSession.ObjectKey },
    };

    /// <summary>
    /// Addresses of the images by asset id; an image that is gone is left out.
    /// </summary>
    /// <param name="assetRepository"></param>
    /// <param name="fileStorage"></param>
    /// <param name="assetIds"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public static async Task<Dictionary<long, string>> ScreenshotUrlsAsync(IStoreasyRepositoryBase<Asset> assetRepository, IFileStorage fileStorage, List<long> assetIds, CancellationToken cancellationToken)
    {
        if (assetIds.Count == 0 || !fileStorage.IsConfigured)
            return [];

        var assets = await assetRepository.GetAllAsync(a => assetIds.Contains(a.Id), projection: a => new Asset { Id = a.Id, ObjectKey = a.ObjectKey }, cancellationToken: cancellationToken);

        return assets.ToDictionary(a => a.Id, a => fileStorage.LogoUrl(a.ObjectKey));
    }
}
