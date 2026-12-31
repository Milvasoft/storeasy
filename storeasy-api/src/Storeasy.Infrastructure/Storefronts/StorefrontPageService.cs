using Microsoft.EntityFrameworkCore;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.DataAccess.EfCore.Utils;
using Milvasoft.Identity.Accessor;
using Storeasy.Application.Dtos.StorefrontDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Extensions;
using Storeasy.Domain.Assets;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Organizations;
using Storeasy.Domain.Storefronts;
using System.Security.Cryptography;
using System.Text;

namespace Storeasy.Infrastructure.Storefronts;

/// <summary>
/// <see cref="IStorefrontPageService"/>: what a visitor sees and downloads. A closed store opens for members only; so does an
/// app shown to members, and an app shown to people with the link needs its key.
/// </summary>
public sealed class StorefrontPageService(IStoreasyRepositoryBase<Storefront> storeRepository,
                                          IStoreasyRepositoryBase<StorefrontApp> listingRepository,
                                          IStoreasyRepositoryBase<StorefrontRelease> releaseRepository,
                                          IStoreasyRepositoryBase<StorefrontDownloadDay> downloadRepository,
                                          IStoreasyRepositoryBase<OrganizationMember> memberRepository,
                                          IStoreasyRepositoryBase<Asset> assetRepository,
                                          IFileStorage fileStorage,
                                          ICurrentUser currentUser,
                                          TimeProvider timeProvider) : IStorefrontPageService
{
    private readonly IStoreasyRepositoryBase<Storefront> _storeRepository = storeRepository;
    private readonly IStoreasyRepositoryBase<StorefrontApp> _listingRepository = listingRepository;
    private readonly IStoreasyRepositoryBase<StorefrontRelease> _releaseRepository = releaseRepository;
    private readonly IStoreasyRepositoryBase<StorefrontDownloadDay> _downloadRepository = downloadRepository;
    private readonly IStoreasyRepositoryBase<OrganizationMember> _memberRepository = memberRepository;
    private readonly IStoreasyRepositoryBase<Asset> _assetRepository = assetRepository;
    private readonly IFileStorage _fileStorage = fileStorage;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly TimeProvider _timeProvider = timeProvider;

    private sealed record Visit(int StoreId, int OrganizationId, string Title, string Description, bool IsOpen, string LogoKey, bool IsMember);

    private sealed record Listing(int Id, int AppId, string Slug, string Name, string Summary, string Description, StorefrontVisibility Visibility, string ShareKey, string IconKey, string StoreIconUrl, List<long> ScreenshotAssetIds, string PackageName, int? CurrentReleaseId);

    /// <inheritdoc/>
    public async Task<Response<StorefrontPageDto>> GetPageAsync(string store, CancellationToken cancellationToken)
    {
        var visit = await VisitAsync(store, cancellationToken);

        if (visit == null || (!visit.IsOpen && !visit.IsMember))
            return Response<StorefrontPageDto>.Error(null, MessageKey.StorefrontNotFound);

        var listings = (await ListingsAsync(visit.StoreId, null, cancellationToken)).Where(a => a.Visibility == StorefrontVisibility.Public || (a.Visibility == StorefrontVisibility.Members && visit.IsMember)).ToList();
        var releaseIds = listings.Select(a => a.CurrentReleaseId.Value).ToList();
        var releases = (await _releaseRepository.GetAllAsync(r => releaseIds.Contains(r.Id), projection: StorefrontViews.Release, cancellationToken: cancellationToken)).ToDictionary(r => r.Id);

        return Response<StorefrontPageDto>.Success(new StorefrontPageDto
        {
            Title = visit.Title,
            Description = visit.Description,
            LogoUrl = _fileStorage.LogoUrl(visit.LogoKey),
            IsOpen = visit.IsOpen,
            IsMember = visit.IsMember,
            Apps = [.. listings.Where(a => releases.ContainsKey(a.CurrentReleaseId.Value)).OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).Select(a => Fill(new StorefrontPageAppDto(), a, releases[a.CurrentReleaseId.Value]))],
        });
    }

    /// <inheritdoc/>
    public async Task<Response<StorefrontPageAppDetailDto>> GetAppAsync(string store, string app, string key, CancellationToken cancellationToken)
    {
        var (visit, listing) = await OpenAsync(store, app, key, cancellationToken);

        if (listing == null)
            return Response<StorefrontPageAppDetailDto>.Error(null, MessageKey.StorefrontAppNotFound);

        var releases = await _releaseRepository.GetAllAsync(r => r.StorefrontAppId == listing.Id, projection: StorefrontViews.Release, cancellationToken: cancellationToken);
        var current = releases.FirstOrDefault(r => r.Id == listing.CurrentReleaseId);

        if (current == null)
            return Response<StorefrontPageAppDetailDto>.Error(null, MessageKey.StorefrontAppNotFound);

        var screenshots = await StorefrontViews.ScreenshotUrlsAsync(_assetRepository, _fileStorage, listing.ScreenshotAssetIds, cancellationToken);

        return Response<StorefrontPageAppDetailDto>.Success(Fill(new StorefrontPageAppDetailDto
        {
            StoreTitle = visit.Title,
            StoreLogoUrl = _fileStorage.LogoUrl(visit.LogoKey),
            IsStoreListed = visit.IsOpen || visit.IsMember,
            IsMember = visit.IsMember,
            Description = listing.Description,
            Screenshots = [.. listing.ScreenshotAssetIds.Where(screenshots.ContainsKey).Select(id => screenshots[id])],
            PackageName = listing.PackageName,
            VersionCode = current.VersionCode,
            Sha256 = current.ArtifactSession.Sha256,
            Signer = current.Signers.FirstOrDefault(),
            Releases =
            [
                .. releases.Where(r => r.VersionCode <= current.VersionCode)
                           .OrderByDescending(r => r.VersionCode)
                           .Take(StorefrontRules.PublicReleaseCount)
                           .Select(r => new StorefrontPageReleaseDto { VersionName = r.VersionName, Notes = r.Notes, PublishedDate = r.PublishedDate }),
            ],
        }, listing, current));
    }

    /// <inheritdoc/>
    public async Task<Response<StorefrontDownloadDto>> DownloadAsync(string store, string app, string key, CancellationToken cancellationToken)
    {
        if (!_fileStorage.IsConfigured)
            return Response<StorefrontDownloadDto>.Error(null, MessageKey.StorageUnavailable);

        var (visit, listing) = await OpenAsync(store, app, key, cancellationToken);
        var release = listing == null
            ? null
            : await _releaseRepository.GetFirstOrDefaultAsync(r => r.Id == listing.CurrentReleaseId && r.StorefrontAppId == listing.Id, projection: StorefrontViews.Release, cancellationToken: cancellationToken);

        if (release == null)
            return Response<StorefrontDownloadDto>.Error(null, MessageKey.StorefrontAppNotFound);

        await CountAsync(visit.OrganizationId, listing.AppId, release.VersionCode, cancellationToken);

        var fileName = AssetRules.SafeFileName($"{listing.Slug}-{release.VersionName ?? release.VersionCode.ToString(System.Globalization.CultureInfo.InvariantCulture)}.apk");

        return Response<StorefrontDownloadDto>.Success(new StorefrontDownloadDto
        {
            Url = _fileStorage.CreateDownloadUrl(release.ArtifactSession.ObjectKey, StorefrontRules.DownloadLifetime, fileName, StorefrontRules.ApkContentType),
            FileName = fileName,
            Size = release.ArtifactSession.Size,
            Sha256 = release.ArtifactSession.Sha256,
        });
    }

    private async Task<Visit> VisitAsync(string slug, CancellationToken cancellationToken)
    {
        if (!StorefrontRules.IsSlug(slug))
            return null;

        var store = await _storeRepository.GetFirstOrDefaultAsync(s => s.Slug == slug && !s.Organization.IsDeleted,
                                                                  projection: s => new { s.Id, s.OrganizationId, s.Title, s.Description, s.IsOpen, s.Organization.LogoKey },
                                                                  cancellationToken: cancellationToken);

        if (store == null)
            return null;

        var isMember = _currentUser.TryGetUserId<int>(out var userId)
                       && await _memberRepository.GetFirstOrDefaultAsync(m => m.OrganizationId == store.OrganizationId && m.UserId == userId, projection: m => (int?)m.Id, cancellationToken: cancellationToken) != null;

        return new Visit(store.Id, store.OrganizationId, store.Title, store.Description, store.IsOpen, store.LogoKey, isMember);
    }

    /// <summary>
    /// The app when the reader may open it; a null listing otherwise.
    /// </summary>
    private async Task<(Visit Visit, Listing Listing)> OpenAsync(string store, string app, string key, CancellationToken cancellationToken)
    {
        var visit = await VisitAsync(store, cancellationToken);
        var listing = visit == null || string.IsNullOrEmpty(app) ? null : (await ListingsAsync(visit.StoreId, app, cancellationToken)).FirstOrDefault();

        if (listing == null)
            return (visit, null);

        var allowed = visit.IsMember || (visit.IsOpen && listing.Visibility switch
        {
            StorefrontVisibility.Public => true,
            StorefrontVisibility.Link => key != null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(listing.ShareKey)),
            _ => false,
        });

        return (visit, allowed ? listing : null);
    }

    private async Task<List<Listing>> ListingsAsync(int storeId, string app, CancellationToken cancellationToken)
        => [.. await _listingRepository.GetAllAsync(a => a.StorefrontId == storeId && a.CurrentReleaseId != null && (app == null || a.Slug == app),
                                                    projection: a => new Listing(a.Id, a.AppId, a.Slug, a.Name, a.Summary, a.Description, a.Visibility, a.ShareKey, a.IconKey, a.App.IconUrl, a.ScreenshotAssetIds, a.PackageName, a.CurrentReleaseId),
                                                    cancellationToken: cancellationToken)];

    private T Fill<T>(T dto, Listing listing, StorefrontRelease release) where T : StorefrontPageAppDto
    {
        dto.Slug = listing.Slug;
        dto.Name = listing.Name;
        dto.Summary = listing.Summary;
        dto.IconUrl = _fileStorage.LogoUrl(listing.IconKey) ?? listing.StoreIconUrl;
        dto.Visibility = listing.Visibility;
        dto.VersionName = release.VersionName;
        dto.MinSdk = release.MinSdk;
        dto.Size = release.ArtifactSession.Size;
        dto.PublishedDate = release.PublishedDate;

        return dto;
    }

    private async Task CountAsync(int organizationId, int appId, long versionCode, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        if (await AddOneAsync() > 0)
            return;

        try
        {
            await _downloadRepository.AddAsync(new StorefrontDownloadDay { OrganizationId = organizationId, AppId = appId, VersionCode = versionCode, Date = today, Downloads = 1 }, cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another first download of the day added the row at the same moment (unique key).
            await AddOneAsync();
        }

        Task<int> AddOneAsync() => _downloadRepository.ExecuteUpdateAsync(d => d.AppId == appId && d.VersionCode == versionCode && d.Date == today,
                                                                          new SetPropertyBuilder<StorefrontDownloadDay>().SetProperty(d => d.Downloads, d => d.Downloads + 1),
                                                                          cancellationToken);
    }
}
