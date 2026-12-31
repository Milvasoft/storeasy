using Microsoft.EntityFrameworkCore;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions.Localization;
using Milvasoft.DataAccess.EfCore.Utils;
using Milvasoft.Identity.Accessor;
using Storeasy.Application.Dtos.StorefrontDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Extensions;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Application.Utils.Models;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Assets;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Intake;
using Storeasy.Domain.Organizations;
using Storeasy.Domain.Storefronts;
using Storeasy.Infrastructure.Intake.Packages;
using System.Globalization;

namespace Storeasy.Infrastructure.Storefronts;

/// <summary>
/// <see cref="IStorefrontService"/>: the store, the pages of its apps and the releases people download. A release points at
/// the package in the build intake; nothing is copied.
/// </summary>
public sealed class StorefrontService(IStoreasyRepositoryBase<Storefront> storeRepository,
                                      IStoreasyRepositoryBase<StorefrontApp> listingRepository,
                                      IStoreasyRepositoryBase<StorefrontRelease> releaseRepository,
                                      IStoreasyRepositoryBase<StorefrontDownloadDay> downloadRepository,
                                      IStoreasyRepositoryBase<App> appRepository,
                                      IStoreasyRepositoryBase<ArtifactSession> sessionRepository,
                                      IStoreasyRepositoryBase<Asset> assetRepository,
                                      IStoreasyRepositoryBase<Organization> organizationRepository,
                                      IFileStorage fileStorage,
                                      IArtifactStorage artifactStorage,
                                      ILogoImageNormalizer imageNormalizer,
                                      ITransactionRunner transactionRunner,
                                      IAuditTrail auditTrail,
                                      ICurrentUser currentUser,
                                      IMilvaLocalizer localizer,
                                      DeploymentOptions deployment,
                                      StorefrontOptions options,
                                      AppOptions appOptions,
                                      TimeProvider timeProvider) : IStorefrontService
{
    private const int _packageCount = 20;

    private readonly IStoreasyRepositoryBase<Storefront> _storeRepository = storeRepository;
    private readonly IStoreasyRepositoryBase<StorefrontApp> _listingRepository = listingRepository;
    private readonly IStoreasyRepositoryBase<StorefrontRelease> _releaseRepository = releaseRepository;
    private readonly IStoreasyRepositoryBase<StorefrontDownloadDay> _downloadRepository = downloadRepository;
    private readonly IStoreasyRepositoryBase<App> _appRepository = appRepository;
    private readonly IStoreasyRepositoryBase<ArtifactSession> _sessionRepository = sessionRepository;
    private readonly IStoreasyRepositoryBase<Asset> _assetRepository = assetRepository;
    private readonly IStoreasyRepositoryBase<Organization> _organizationRepository = organizationRepository;
    private readonly IFileStorage _fileStorage = fileStorage;
    private readonly IArtifactStorage _artifactStorage = artifactStorage;
    private readonly ILogoImageNormalizer _imageNormalizer = imageNormalizer;
    private readonly ITransactionRunner _transactionRunner = transactionRunner;
    private readonly IAuditTrail _auditTrail = auditTrail;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly IMilvaLocalizer _localizer = localizer;
    private readonly DeploymentOptions _deployment = deployment;
    private readonly StorefrontOptions _options = options;
    private readonly AppOptions _appOptions = appOptions;
    private readonly TimeProvider _timeProvider = timeProvider;

    #region Store

    /// <inheritdoc/>
    public async Task<Response<StorefrontOverviewDto>> GetOverviewAsync(int organizationId, CancellationToken cancellationToken)
    {
        var store = await StoreAsync(organizationId, cancellationToken);

        if (store == null)
        {
            var slug = await _organizationRepository.GetFirstOrDefaultAsync(o => o.Id == organizationId, projection: o => o.Slug, cancellationToken: cancellationToken);

            return Response<StorefrontOverviewDto>.Success(new StorefrontOverviewDto { CanCreate = MayCreate(organizationId), SuggestedSlug = StorefrontRules.IsSlug(slug) ? slug : null });
        }

        var listings = await _listingRepository.GetAllAsync(a => a.OrganizationId == organizationId, cancellationToken: cancellationToken);

        return Response<StorefrontOverviewDto>.Success(new StorefrontOverviewDto
        {
            Store = StoreDto(store),
            CanCreate = true,
            Apps = [.. (await AppDtosAsync(store, [.. listings], cancellationToken)).OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase)],
        });
    }

    /// <inheritdoc/>
    public async Task<Response<StorefrontDto>> SaveAsync(int organizationId, string slug, string title, string description, bool isOpen, CancellationToken cancellationToken)
    {
        slug = slug.Trim();

        var store = await StoreAsync(organizationId, cancellationToken);

        if (store == null && !MayCreate(organizationId))
            return Response<StorefrontDto>.Error(null, MessageKey.StorefrontNotAllowed);

        if (await _storeRepository.GetFirstOrDefaultAsync(s => s.Slug == slug && s.OrganizationId != organizationId, projection: s => (int?)s.Id, cancellationToken: cancellationToken) != null)
            return Response<StorefrontDto>.Error(null, MessageKey.StorefrontSlugTaken);

        store ??= new Storefront { OrganizationId = organizationId };
        store.Slug = slug;
        store.Title = title.Trim();
        store.Description = Text(description);
        store.IsOpen = isOpen;

        try
        {
            if (store.Id == 0)
                await _storeRepository.AddAsync(store, cancellationToken);
            else
                await _storeRepository.UpdateAsync(store, cancellationToken, s => s.Slug, s => s.Title, s => s.Description, s => s.IsOpen);
        }
        catch (DbUpdateException)
        {
            // The address was taken, or the store created, at the same moment (unique keys).
            return Response<StorefrontDto>.Error(null, MessageKey.StorefrontSlugTaken);
        }

        await _auditTrail.WriteAsync(organizationId,
                                     AuditAction.StorefrontSaved,
                                     store.Id.ToString(CultureInfo.InvariantCulture),
                                     $"Own store {store.Title} saved at {store.Slug}, {(store.IsOpen ? "open" : "closed")}.",
                                     details: new { store.Slug, store.Title, store.IsOpen },
                                     cancellationToken: cancellationToken);

        return Response<StorefrontDto>.Success(StoreDto(store));
    }

    /// <summary>
    /// A hosted server answers for what strangers would hand out from its address, so there a store is opened with the
    /// administrator's consent only.
    /// </summary>
    private bool MayCreate(int organizationId)
        => _deployment.IsSingleTeam || _options.Organizations.Contains(organizationId) || _currentUser.GetUserType() == UserType.Manager;

    #endregion

    #region Apps

    /// <inheritdoc/>
    public async Task<Response<StorefrontAppDetailDto>> GetAppAsync(int organizationId, int storefrontAppId, CancellationToken cancellationToken)
    {
        var store = await StoreAsync(organizationId, cancellationToken);
        var listing = store == null ? null : await ListingAsync(organizationId, storefrontAppId, cancellationToken);

        if (listing == null)
            return Response<StorefrontAppDetailDto>.Error(null, MessageKey.StorefrontAppNotFound);

        var releases = await ReleasesAsync([listing.Id], cancellationToken);
        var downloads = await _downloadRepository.GetAllAsync(d => d.AppId == listing.AppId && d.OrganizationId == organizationId, cancellationToken: cancellationToken);

        return Response<StorefrontAppDetailDto>.Success(new StorefrontAppDetailDto
        {
            App = (await AppDtosAsync(store, [listing], cancellationToken))[0],
            Releases = [.. releases.OrderByDescending(r => r.VersionCode).Select(r => ReleaseDto(r, listing.CurrentReleaseId, downloads.Where(d => d.VersionCode == r.VersionCode).Sum(d => d.Downloads)))],
            Packages = [.. (await PackagesAsync([listing.AppId], cancellationToken)).Take(_packageCount).Select(PackageDto)],
        });
    }

    /// <inheritdoc/>
    public async Task<Response<StorefrontAppDto>> SaveAppAsync(int organizationId, StorefrontAppInput input, CancellationToken cancellationToken)
    {
        var store = await StoreAsync(organizationId, cancellationToken);

        if (store == null)
            return Response<StorefrontAppDto>.Error(null, MessageKey.StorefrontMissing);

        var (listing, error) = await ListingToSaveAsync(store, input, cancellationToken);

        if (error != null)
            return Response<StorefrontAppDto>.Error(null, error);

        var previousIcon = listing.IconKey;
        var previousScreenshots = listing.ScreenshotAssetIds;

        if (input.ScreenshotAssetIds != null && !await UseScreenshotsAsync(listing, [.. input.ScreenshotAssetIds.Distinct()], cancellationToken))
            return Response<StorefrontAppDto>.Error(null, MessageKey.StorefrontImageInvalid);

        if (input.RemoveIcon)
            listing.IconKey = null;

        if (input.IconAssetId is long iconAssetId && !await UseIconAsync(listing, iconAssetId, cancellationToken))
            return Response<StorefrontAppDto>.Error(null, MessageKey.StorefrontImageInvalid);

        listing.Name = input.Name.Trim();
        listing.Summary = Text(input.Summary);
        listing.Description = Text(input.Description);
        listing.Visibility = input.Visibility;

        try
        {
            await _transactionRunner.RunAsync(() => StoreListingAsync(listing, cancellationToken));
        }
        catch (DbUpdateException)
        {
            // The same app was added at the same moment (unique key).
            if (listing.IconKey != previousIcon && listing.IconKey != null)
                await _fileStorage.DeleteAsync(listing.IconKey, cancellationToken);

            return Response<StorefrontAppDto>.Error(null, MessageKey.StorefrontAppExists);
        }

        if (previousIcon != null && previousIcon != listing.IconKey)
            await _fileStorage.DeleteAsync(previousIcon, cancellationToken);

        await DeleteAssetsAsync(organizationId, [.. previousScreenshots.Except(listing.ScreenshotAssetIds)], cancellationToken);

        await _auditTrail.WriteAsync(organizationId,
                                     AuditAction.StorefrontAppSaved,
                                     listing.Id.ToString(CultureInfo.InvariantCulture),
                                     $"{listing.Name} saved in the own store, seen by {Audience(listing.Visibility)}.",
                                     details: new { listing.AppId, listing.Slug, listing.Visibility },
                                     cancellationToken: cancellationToken);

        return Response<StorefrontAppDto>.Success((await AppDtosAsync(store, [listing], cancellationToken))[0]);
    }

    /// <inheritdoc/>
    public async Task<Response<StorefrontAppDto>> RenewShareKeyAsync(int organizationId, int storefrontAppId, CancellationToken cancellationToken)
    {
        var store = await StoreAsync(organizationId, cancellationToken);
        var listing = store == null ? null : await ListingAsync(organizationId, storefrontAppId, cancellationToken);

        if (listing == null)
            return Response<StorefrontAppDto>.Error(null, MessageKey.StorefrontAppNotFound);

        listing.ShareKey = SecureTokens.Create(string.Empty);

        await _listingRepository.UpdateAsync(listing, cancellationToken, a => a.ShareKey);

        await _auditTrail.WriteAsync(organizationId,
                                     AuditAction.StorefrontAppSaved,
                                     listing.Id.ToString(CultureInfo.InvariantCulture),
                                     $"The own store link of {listing.Name} was renewed; the old link stopped working.",
                                     details: new { listing.AppId },
                                     cancellationToken: cancellationToken);

        return Response<StorefrontAppDto>.Success((await AppDtosAsync(store, [listing], cancellationToken))[0]);
    }

    /// <inheritdoc/>
    public async Task<Response<int>> RemoveAppAsync(int organizationId, int storefrontAppId, CancellationToken cancellationToken)
    {
        var listing = await ListingAsync(organizationId, storefrontAppId, cancellationToken);

        if (listing == null)
            return Response<int>.Error(0, MessageKey.StorefrontAppNotFound);

        await _listingRepository.ExecuteDeleteAsync(a => a.Id == listing.Id && a.OrganizationId == organizationId, cancellationToken: cancellationToken);

        if (listing.IconKey != null)
            await _fileStorage.DeleteAsync(listing.IconKey, cancellationToken);

        await DeleteAssetsAsync(organizationId, listing.ScreenshotAssetIds, cancellationToken);

        await _auditTrail.WriteAsync(organizationId,
                                     AuditAction.StorefrontAppRemoved,
                                     listing.Id.ToString(CultureInfo.InvariantCulture),
                                     $"{listing.Name} and its releases were removed from the own store.",
                                     details: new { listing.AppId, listing.Slug },
                                     cancellationToken: cancellationToken);

        return Response<int>.Success(listing.Id);
    }

    private async Task<(StorefrontApp Listing, string Error)> ListingToSaveAsync(Storefront store, StorefrontAppInput input, CancellationToken cancellationToken)
    {
        if (input.StorefrontAppId is int id)
            return await ListingAsync(store.OrganizationId, id, cancellationToken) is { } listing ? (listing, null) : (null, MessageKey.StorefrontAppNotFound);

        if (input.AppId is int appId)
        {
            var app = await _appRepository.GetFirstOrDefaultAsync(a => a.Id == appId && a.OrganizationId == store.OrganizationId,
                                                                  projection: a => new { a.Id, InStore = a.StorefrontApp != null },
                                                                  cancellationToken: cancellationToken);

            if (app == null)
                return (null, MessageKey.AppNotFound);

            if (app.InStore)
                return (null, MessageKey.StorefrontAppExists);
        }

        var taken = await _listingRepository.GetAllAsync(a => a.StorefrontId == store.Id, projection: a => new StorefrontApp { Slug = a.Slug }, cancellationToken: cancellationToken);

        return (new StorefrontApp
        {
            OrganizationId = store.OrganizationId,
            StorefrontId = store.Id,
            AppId = input.AppId ?? 0,
            Slug = StorefrontRules.AppSlug(input.Name, [.. taken.Select(a => a.Slug)]),
            ShareKey = SecureTokens.Create(string.Empty),
        }, null);
    }

    private async Task StoreListingAsync(StorefrontApp listing, CancellationToken cancellationToken)
    {
        // An app that is in no other store gets its storeasy app here, and that app follows the name given here.
        if (listing.AppId == 0)
        {
            var app = new App { OrganizationId = listing.OrganizationId, Name = listing.Name };

            await _appRepository.AddAsync(app, cancellationToken);

            listing.AppId = app.Id;
        }
        else
        {
            await _appRepository.ExecuteUpdateAsync(a => a.Id == listing.AppId && a.OrganizationId == listing.OrganizationId && !a.StoreApps.Any(),
                                                    new SetPropertyBuilder<App>().SetPropertyValue(a => a.Name, listing.Name),
                                                    cancellationToken);
        }

        if (listing.Id == 0)
            await _listingRepository.AddAsync(listing, cancellationToken);
        else
            await _listingRepository.UpdateAsync(listing, cancellationToken, a => a.Name, a => a.Summary, a => a.Description, a => a.Visibility, a => a.IconKey, a => a.ScreenshotAssetIds);
    }

    /// <summary>
    /// Stores the uploaded icon as a square PNG of its own; false when it is not an image.
    /// </summary>
    private async Task<bool> UseIconAsync(StorefrontApp listing, long assetId, CancellationToken cancellationToken)
    {
        var asset = await ImageAsync(listing.OrganizationId, assetId, cancellationToken);

        if (asset == null || asset.Size > OrganizationLogoRules.MaxBytes)
            return false;

        var png = _imageNormalizer.Normalize(await _artifactStorage.ReadRangeAsync(asset.ObjectKey, 0, (int)asset.Size, cancellationToken));

        if (png == null)
            return false;

        var key = $"org/{listing.OrganizationId}/own-store/icon/{Guid.NewGuid():N}.png";

        using (var content = new MemoryStream(png, writable: false))
            await _fileStorage.WriteAsync(key, content, OrganizationLogoRules.OutputContentType, cancellationToken);

        listing.IconKey = key;

        await DeleteAssetsAsync(listing.OrganizationId, [assetId], cancellationToken);

        return true;
    }

    /// <summary>
    /// Sets the screenshots; false when one is not an image of the organization. The ones already there were checked before.
    /// </summary>
    private async Task<bool> UseScreenshotsAsync(StorefrontApp listing, List<long> assetIds, CancellationToken cancellationToken)
    {
        foreach (var assetId in assetIds.Except(listing.ScreenshotAssetIds))
        {
            if (await ImageAsync(listing.OrganizationId, assetId, cancellationToken) == null)
                return false;
        }

        listing.ScreenshotAssetIds = assetIds;

        return true;
    }

    /// <summary>
    /// The uploaded store image, when what it holds is the image type it was declared as.
    /// </summary>
    private async Task<Asset> ImageAsync(int organizationId, long assetId, CancellationToken cancellationToken)
    {
        var asset = await _assetRepository.GetFirstOrDefaultAsync(a => a.Id == assetId && a.OrganizationId == organizationId && a.Purpose == AssetPurpose.StorefrontImage && a.Status == AssetStatus.Uploaded,
                                                                  projection: a => new Asset { Id = a.Id, ObjectKey = a.ObjectKey, ContentType = a.ContentType, Size = a.Size },
                                                                  cancellationToken: cancellationToken);

        if (asset == null)
            return null;

        var start = await _artifactStorage.ReadRangeAsync(asset.ObjectKey, 0, (int)Math.Min(asset.Size, 16), cancellationToken);

        return OrganizationLogoRules.DetectContentType(start) is { } detected && detected == asset.ContentType?.ToLowerInvariant() ? asset : null;
    }

    private async Task DeleteAssetsAsync(int organizationId, List<long> assetIds, CancellationToken cancellationToken)
    {
        if (assetIds.Count == 0)
            return;

        var assets = await _assetRepository.GetAllAsync(a => assetIds.Contains(a.Id) && a.OrganizationId == organizationId && a.Purpose == AssetPurpose.StorefrontImage,
                                                        projection: a => new Asset { Id = a.Id, ObjectKey = a.ObjectKey },
                                                        cancellationToken: cancellationToken);

        foreach (var asset in assets)
            await _fileStorage.DeleteAsync(asset.ObjectKey, cancellationToken);

        await _assetRepository.ExecuteDeleteAsync(a => assetIds.Contains(a.Id) && a.OrganizationId == organizationId && a.Purpose == AssetPurpose.StorefrontImage, cancellationToken: cancellationToken);
    }

    #endregion

    #region Releases

    /// <inheritdoc/>
    public async Task<Response<StorefrontReleaseDto>> PublishAsync(int organizationId, int storefrontAppId, long sessionId, string notes, CancellationToken cancellationToken)
    {
        var listing = await ListingAsync(organizationId, storefrontAppId, cancellationToken);

        if (listing == null)
            return Response<StorefrontReleaseDto>.Error(null, MessageKey.StorefrontAppNotFound);

        var session = (await PackagesAsync([listing.AppId], cancellationToken)).Find(s => s.Id == sessionId);

        if (session == null || !long.TryParse(session.Package.VersionCode, NumberStyles.Integer, CultureInfo.InvariantCulture, out var versionCode))
            return Response<StorefrontReleaseDto>.Error(null, MessageKey.StorefrontPackageNotReady);

        if (listing.PackageName != null && listing.PackageName != session.Package.Identifier)
            return Error<StorefrontReleaseDto>(MessageKey.StorefrontPackageMismatch, session.Package.Identifier, listing.PackageName);

        var latest = (await ReleasesAsync([listing.Id], cancellationToken)).MaxBy(r => r.VersionCode);

        if (latest != null && versionCode <= latest.VersionCode)
            return Error<StorefrontReleaseDto>(MessageKey.StorefrontVersionNotHigher, latest.VersionCode);

        List<string> signers;

        try
        {
            signers = await new ApkSignerReader(_artifactStorage).ReadAsync(session.ObjectKey, session.Size, cancellationToken);
        }
        catch (InvalidDataException)
        {
            return Response<StorefrontReleaseDto>.Error(null, MessageKey.StorefrontPackageNotReady);
        }

        if (signers.Count == 0)
            return Response<StorefrontReleaseDto>.Error(null, MessageKey.StorefrontPackageUnsigned);

        if (latest != null && !StorefrontRules.SameSigner(latest.Signers, signers))
            return Response<StorefrontReleaseDto>.Error(null, MessageKey.StorefrontSignerMismatch);

        var release = new StorefrontRelease
        {
            OrganizationId = organizationId,
            StorefrontAppId = listing.Id,
            ArtifactSessionId = session.Id,
            VersionName = session.Package.VersionName is { Length: > 100 } name ? name[..100] : session.Package.VersionName,
            VersionCode = versionCode,
            MinSdk = int.TryParse(session.Package.MinOs, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minSdk) ? minSdk : null,
            Signers = signers,
            Notes = Text(notes),
            PublishedDate = _timeProvider.GetUtcNow().UtcDateTime,
            PublishedByUserName = _currentUser.UserName,
        };

        try
        {
            await _transactionRunner.RunAsync(async () =>
            {
                await _releaseRepository.AddAsync(release, cancellationToken);

                listing.PackageName = session.Package.Identifier;
                listing.CurrentReleaseId = release.Id;

                await _listingRepository.UpdateAsync(listing, cancellationToken, a => a.PackageName, a => a.CurrentReleaseId);
            });
        }
        catch (DbUpdateException)
        {
            // The same version was published at the same moment (unique key).
            return Error<StorefrontReleaseDto>(MessageKey.StorefrontVersionNotHigher, versionCode);
        }

        await _auditTrail.WriteAsync(organizationId,
                                     AuditAction.StorefrontReleasePublished,
                                     release.Id.ToString(CultureInfo.InvariantCulture),
                                     $"{listing.Name} {release.VersionName} ({release.VersionCode}) published in the own store.",
                                     details: new { listing.AppId, release.VersionName, release.VersionCode, SessionId = session.Id, session.Sha256 },
                                     cancellationToken: cancellationToken);

        release.ArtifactSession = session;

        return Response<StorefrontReleaseDto>.Success(ReleaseDto(release, release.Id, 0));
    }

    /// <inheritdoc/>
    public async Task<Response<StorefrontReleaseDto>> UpdateReleaseAsync(int organizationId, int releaseId, string notes, bool makeCurrent, CancellationToken cancellationToken)
    {
        var (listing, release) = await FindReleaseAsync(organizationId, releaseId, cancellationToken);

        if (release == null)
            return Response<StorefrontReleaseDto>.Error(null, MessageKey.StorefrontReleaseNotFound);

        if (notes != null && Text(notes) != release.Notes)
        {
            release.Notes = Text(notes);

            await _releaseRepository.ExecuteUpdateAsync(r => r.Id == release.Id, new SetPropertyBuilder<StorefrontRelease>().SetPropertyValue(r => r.Notes, release.Notes), cancellationToken);
        }

        var switched = makeCurrent && listing.CurrentReleaseId != release.Id;

        if (switched)
        {
            listing.CurrentReleaseId = release.Id;

            await _listingRepository.UpdateAsync(listing, cancellationToken, a => a.CurrentReleaseId);
        }

        await _auditTrail.WriteAsync(organizationId,
                                     AuditAction.StorefrontReleaseChanged,
                                     release.Id.ToString(CultureInfo.InvariantCulture),
                                     switched ? $"The own store offers {listing.Name} {release.VersionName} ({release.VersionCode}) now." : $"The notes of {listing.Name} {release.VersionName} ({release.VersionCode}) changed in the own store.",
                                     details: new { listing.AppId, release.VersionName, release.VersionCode },
                                     cancellationToken: cancellationToken);

        var downloads = await _downloadRepository.GetAllAsync(d => d.AppId == listing.AppId && d.VersionCode == release.VersionCode, cancellationToken: cancellationToken);

        return Response<StorefrontReleaseDto>.Success(ReleaseDto(release, listing.CurrentReleaseId, downloads.Sum(d => d.Downloads)));
    }

    /// <inheritdoc/>
    public async Task<Response<int>> RemoveReleaseAsync(int organizationId, int releaseId, CancellationToken cancellationToken)
    {
        var (listing, release) = await FindReleaseAsync(organizationId, releaseId, cancellationToken);

        if (release == null)
            return Response<int>.Error(0, MessageKey.StorefrontReleaseNotFound);

        var last = (await ReleasesAsync([listing.Id], cancellationToken)).Count == 1;

        await _transactionRunner.RunAsync(async () =>
        {
            await _releaseRepository.ExecuteDeleteAsync(r => r.Id == release.Id, cancellationToken: cancellationToken);

            if (listing.CurrentReleaseId == release.Id)
                listing.CurrentReleaseId = null;

            // Without a release no phone waits for an update: the next package may have another name and key.
            if (last)
                listing.PackageName = null;

            await _listingRepository.UpdateAsync(listing, cancellationToken, a => a.CurrentReleaseId, a => a.PackageName);
        });

        await _auditTrail.WriteAsync(organizationId,
                                     AuditAction.StorefrontReleaseRemoved,
                                     release.Id.ToString(CultureInfo.InvariantCulture),
                                     $"{listing.Name} {release.VersionName} ({release.VersionCode}) removed from the own store.",
                                     details: new { listing.AppId, release.VersionName, release.VersionCode },
                                     cancellationToken: cancellationToken);

        return Response<int>.Success(release.Id);
    }

    private async Task<(StorefrontApp Listing, StorefrontRelease Release)> FindReleaseAsync(int organizationId, int releaseId, CancellationToken cancellationToken)
    {
        var listingId = await _releaseRepository.GetFirstOrDefaultAsync(r => r.Id == releaseId && r.OrganizationId == organizationId, projection: r => (int?)r.StorefrontAppId, cancellationToken: cancellationToken);

        if (listingId == null)
            return (null, null);

        var listing = await ListingAsync(organizationId, listingId.Value, cancellationToken);
        var release = (await ReleasesAsync([listingId.Value], cancellationToken)).Find(r => r.Id == releaseId);

        return listing == null ? (null, null) : (listing, release);
    }

    #endregion

    private Task<Storefront> StoreAsync(int organizationId, CancellationToken cancellationToken)
        => _storeRepository.GetFirstOrDefaultAsync(s => s.OrganizationId == organizationId, cancellationToken: cancellationToken);

    private Task<StorefrontApp> ListingAsync(int organizationId, int id, CancellationToken cancellationToken)
        => _listingRepository.GetFirstOrDefaultAsync(a => a.Id == id && a.OrganizationId == organizationId, cancellationToken: cancellationToken);

    private async Task<List<StorefrontRelease>> ReleasesAsync(List<int> listingIds, CancellationToken cancellationToken)
        => [.. await _releaseRepository.GetAllAsync(r => listingIds.Contains(r.StorefrontAppId), projection: StorefrontViews.Release, cancellationToken: cancellationToken)];

    /// <summary>
    /// The uploaded APK packages of the apps that are read, still stored and not published, newest first. One the intake
    /// refused counts too: Google Play's rules may have refused it before the app was in the store.
    /// </summary>
    private async Task<List<ArtifactSession>> PackagesAsync(List<int> appIds, CancellationToken cancellationToken)
    {
        var sessions = await _sessionRepository.GetAllAsync(s => appIds.Contains(s.AppId)
                                                                 && s.Platform == ArtifactPlatform.Android
                                                                 && !s.PackageDeleted
                                                                 && s.Package != null
                                                                 && s.StorefrontRelease == null
                                                                 && (s.Status == ArtifactSessionStatus.Held || s.Status == ArtifactSessionStatus.Delivered || s.Status == ArtifactSessionStatus.Rejected || s.Status == ArtifactSessionStatus.Failed),
                                                            projection: s => new ArtifactSession { Id = s.Id, AppId = s.AppId, FileName = s.FileName, Size = s.Size, Sha256 = s.Sha256, ObjectKey = s.ObjectKey, Package = s.Package, StartDate = s.StartDate },
                                                            cancellationToken: cancellationToken);

        return [.. sessions.Where(s => s.Package.Kind == PackageKind.Apk).OrderByDescending(s => s.Id)];
    }

    private async Task<List<StorefrontAppDto>> AppDtosAsync(Storefront store, List<StorefrontApp> listings, CancellationToken cancellationToken)
    {
        if (listings.Count == 0)
            return [];

        var appIds = listings.Select(a => a.AppId).ToList();
        var icons = (await _appRepository.GetAllAsync(a => appIds.Contains(a.Id), projection: a => new App { Id = a.Id, IconUrl = a.IconUrl }, cancellationToken: cancellationToken)).ToDictionary(a => a.Id, a => a.IconUrl);
        var releases = (await ReleasesAsync([.. listings.Select(a => a.Id)], cancellationToken)).ToLookup(r => r.StorefrontAppId);
        var downloads = (await _downloadRepository.GetAllAsync(d => appIds.Contains(d.AppId), cancellationToken: cancellationToken)).ToLookup(d => d.AppId);
        var packages = (await PackagesAsync(appIds, cancellationToken)).ToLookup(s => s.AppId);
        var screenshotIds = listings.SelectMany(a => a.ScreenshotAssetIds).ToList();
        var screenshots = await StorefrontViews.ScreenshotUrlsAsync(_assetRepository, _fileStorage, screenshotIds, cancellationToken);
        var recent = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime).AddDays(-29);

        return
        [
            .. listings.Select(listing =>
            {
                var current = releases[listing.Id].FirstOrDefault(r => r.Id == listing.CurrentReleaseId);
                var highest = releases[listing.Id].Select(r => r.VersionCode).DefaultIfEmpty(long.MinValue).Max();
                var waiting = packages[listing.AppId].FirstOrDefault();

                return new StorefrontAppDto
                {
                    Id = listing.Id,
                    AppId = listing.AppId,
                    Name = listing.Name,
                    Slug = listing.Slug,
                    Visibility = listing.Visibility,
                    Url = AppUrl(store, listing),
                    ShareKey = listing.Visibility == StorefrontVisibility.Link ? listing.ShareKey : null,
                    Summary = listing.Summary,
                    Description = listing.Description,
                    IconUrl = _fileStorage.LogoUrl(listing.IconKey) ?? icons.GetValueOrDefault(listing.AppId),
                    HasOwnIcon = listing.IconKey != null,
                    Screenshots = [.. listing.ScreenshotAssetIds.Where(screenshots.ContainsKey).Select(id => new StorefrontScreenshotDto { AssetId = id, Url = screenshots[id] })],
                    PackageName = listing.PackageName,
                    Current = current == null ? null : ReleaseDto(current, listing.CurrentReleaseId, downloads[listing.AppId].Where(d => d.VersionCode == current.VersionCode).Sum(d => d.Downloads)),
                    Downloads = downloads[listing.AppId].Sum(d => d.Downloads),
                    RecentDownloads = downloads[listing.AppId].Where(d => d.Date >= recent).Sum(d => d.Downloads),
                    Waiting = waiting != null && long.TryParse(waiting.Package.VersionCode, NumberStyles.Integer, CultureInfo.InvariantCulture, out var code) && code > highest ? PackageDto(waiting) : null,
                };
            }),
        ];
    }

    private StorefrontDto StoreDto(Storefront store) => new()
    {
        Slug = store.Slug,
        Title = store.Title,
        Description = store.Description,
        IsOpen = store.IsOpen,
        Url = StoreUrl(store),
    };

    private string StoreUrl(Storefront store) => $"{(_appOptions.BaseUrl ?? string.Empty).TrimEnd('/')}/store/{store.Slug}";

    private string AppUrl(Storefront store, StorefrontApp listing)
        => $"{StoreUrl(store)}/{listing.Slug}{(listing.Visibility == StorefrontVisibility.Link ? $"?key={Uri.EscapeDataString(listing.ShareKey)}" : string.Empty)}";

    private static StorefrontReleaseDto ReleaseDto(StorefrontRelease release, int? currentId, long downloads) => new()
    {
        Id = release.Id,
        SessionId = release.ArtifactSessionId,
        VersionName = release.VersionName,
        VersionCode = release.VersionCode,
        MinSdk = release.MinSdk,
        Size = release.ArtifactSession.Size,
        Sha256 = release.ArtifactSession.Sha256,
        Signer = release.Signers.FirstOrDefault(),
        Notes = release.Notes,
        PublishedDate = release.PublishedDate,
        PublishedByUserName = release.PublishedByUserName,
        IsCurrent = release.Id == currentId,
        Downloads = downloads,
    };

    private static StorefrontPackageDto PackageDto(ArtifactSession session) => new()
    {
        SessionId = session.Id,
        FileName = session.FileName,
        Size = session.Size,
        PackageName = session.Package.Identifier,
        VersionName = session.Package.VersionName,
        VersionCode = session.Package.VersionCode,
        UploadedDate = session.StartDate,
    };

    private Response<T> Error<T>(string key, params object[] arguments) => Response<T>.Error(default, new ResponseMessage(key, _localizer[key, arguments]));

    private static string Audience(StorefrontVisibility visibility) => visibility switch
    {
        StorefrontVisibility.Link => "people with the link",
        StorefrontVisibility.Members => "members",
        _ => "everyone",
    };

    private static string Text(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
