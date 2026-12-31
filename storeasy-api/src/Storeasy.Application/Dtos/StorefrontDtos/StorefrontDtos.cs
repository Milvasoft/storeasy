using Storeasy.Domain.Enums;

namespace Storeasy.Application.Dtos.StorefrontDtos;

/// <summary>
/// The organization's own store.
/// </summary>
public class StorefrontDto
{
    /// <summary>Address of the store page (<c>/store/{slug}</c>).</summary>
    public string Slug { get; set; }

    /// <summary>Name on the page.</summary>
    public string Title { get; set; }

    /// <summary>Text under the name.</summary>
    public string Description { get; set; }

    /// <summary>False while only members can open it.</summary>
    public bool IsOpen { get; set; }

    /// <summary>Full address of the store page.</summary>
    public string Url { get; set; }
}

/// <summary>
/// The own store with its apps, as its managers see it.
/// </summary>
public class StorefrontOverviewDto
{
    /// <summary>The store; null until it is created.</summary>
    public StorefrontDto Store { get; set; }

    /// <summary>False when this server does not let the organization create a store.</summary>
    public bool CanCreate { get; set; }

    /// <summary>Address offered for a new store.</summary>
    public string SuggestedSlug { get; set; }

    /// <summary>Apps in the store, by name.</summary>
    public List<StorefrontAppDto> Apps { get; set; } = [];
}

/// <summary>
/// An app of the own store.
/// </summary>
public class StorefrontAppDto
{
    /// <summary>Id in the store.</summary>
    public int Id { get; set; }

    /// <summary>The storeasy app.</summary>
    public int AppId { get; set; }

    /// <summary>Name on the page.</summary>
    public string Name { get; set; }

    /// <summary>Address in the store.</summary>
    public string Slug { get; set; }

    /// <summary>Who finds it.</summary>
    public StorefrontVisibility Visibility { get; set; }

    /// <summary>Full address of its page; with the key when only people with the link open it.</summary>
    public string Url { get; set; }

    /// <summary>Key in the link; null unless only people with the link open it.</summary>
    public string ShareKey { get; set; }

    /// <summary>One line under the name.</summary>
    public string Summary { get; set; }

    /// <summary>Description.</summary>
    public string Description { get; set; }

    /// <summary>Icon: the uploaded one, else the one of its store record.</summary>
    public string IconUrl { get; set; }

    /// <summary>True when the icon was uploaded for the store.</summary>
    public bool HasOwnIcon { get; set; }

    /// <summary>Screenshots in their order.</summary>
    public List<StorefrontScreenshotDto> Screenshots { get; set; } = [];

    /// <summary>Package name of its releases; null before the first one.</summary>
    public string PackageName { get; set; }

    /// <summary>The release people download; null while nothing is published.</summary>
    public StorefrontReleaseDto Current { get; set; }

    /// <summary>All downloads.</summary>
    public long Downloads { get; set; }

    /// <summary>Downloads of the last 30 days.</summary>
    public long RecentDownloads { get; set; }

    /// <summary>The newest package that is not published yet and has a higher version than the published ones; null when there is none.</summary>
    public StorefrontPackageDto Waiting { get; set; }
}

/// <summary>
/// A screenshot of an app in the own store.
/// </summary>
public class StorefrontScreenshotDto
{
    /// <summary>Its asset.</summary>
    public long AssetId { get; set; }

    /// <summary>Address of the image; works for some hours.</summary>
    public string Url { get; set; }
}

/// <summary>
/// An app of the own store with its releases and the packages that can be published.
/// </summary>
public class StorefrontAppDetailDto
{
    /// <summary>The app.</summary>
    public StorefrontAppDto App { get; set; }

    /// <summary>Published releases, newest version first.</summary>
    public List<StorefrontReleaseDto> Releases { get; set; } = [];

    /// <summary>Uploaded APK packages that are not published, newest first.</summary>
    public List<StorefrontPackageDto> Packages { get; set; } = [];
}

/// <summary>
/// A release of the own store.
/// </summary>
public class StorefrontReleaseDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>The intake session of the package.</summary>
    public long SessionId { get; set; }

    /// <summary>Version name.</summary>
    public string VersionName { get; set; }

    /// <summary>Version code.</summary>
    public long VersionCode { get; set; }

    /// <summary>Lowest Android API level.</summary>
    public int? MinSdk { get; set; }

    /// <summary>Size in bytes.</summary>
    public long Size { get; set; }

    /// <summary>SHA-256 of the file.</summary>
    public string Sha256 { get; set; }

    /// <summary>SHA-256 of the signing certificate.</summary>
    public string Signer { get; set; }

    /// <summary>What is new.</summary>
    public string Notes { get; set; }

    /// <summary>When it was published.</summary>
    public DateTime PublishedDate { get; set; }

    /// <summary>Who published it.</summary>
    public string PublishedByUserName { get; set; }

    /// <summary>True for the release people download.</summary>
    public bool IsCurrent { get; set; }

    /// <summary>Downloads of the version.</summary>
    public long Downloads { get; set; }
}

/// <summary>
/// An uploaded package that can be published in the own store.
/// </summary>
public class StorefrontPackageDto
{
    /// <summary>Its intake session.</summary>
    public long SessionId { get; set; }

    /// <summary>File name.</summary>
    public string FileName { get; set; }

    /// <summary>Size in bytes.</summary>
    public long Size { get; set; }

    /// <summary>Package name.</summary>
    public string PackageName { get; set; }

    /// <summary>Version name.</summary>
    public string VersionName { get; set; }

    /// <summary>Version code.</summary>
    public string VersionCode { get; set; }

    /// <summary>When it was uploaded.</summary>
    public DateTime UploadedDate { get; set; }
}

/// <summary>
/// The store page people open.
/// </summary>
public class StorefrontPageDto
{
    /// <summary>Name of the store.</summary>
    public string Title { get; set; }

    /// <summary>Text under the name.</summary>
    public string Description { get; set; }

    /// <summary>Logo of the organization.</summary>
    public string LogoUrl { get; set; }

    /// <summary>False when only members see the page.</summary>
    public bool IsOpen { get; set; }

    /// <summary>True when the reader is a signed in member.</summary>
    public bool IsMember { get; set; }

    /// <summary>Apps with a published release, by name.</summary>
    public List<StorefrontPageAppDto> Apps { get; set; } = [];
}

/// <summary>
/// An app on the store page.
/// </summary>
public class StorefrontPageAppDto
{
    /// <summary>Address in the store.</summary>
    public string Slug { get; set; }

    /// <summary>Name.</summary>
    public string Name { get; set; }

    /// <summary>One line under the name.</summary>
    public string Summary { get; set; }

    /// <summary>Icon.</summary>
    public string IconUrl { get; set; }

    /// <summary>Who finds it.</summary>
    public StorefrontVisibility Visibility { get; set; }

    /// <summary>Version name.</summary>
    public string VersionName { get; set; }

    /// <summary>Lowest Android API level.</summary>
    public int? MinSdk { get; set; }

    /// <summary>Size in bytes.</summary>
    public long Size { get; set; }

    /// <summary>When the version was published.</summary>
    public DateTime PublishedDate { get; set; }
}

/// <summary>
/// The page of an app in the own store.
/// </summary>
public class StorefrontPageAppDetailDto : StorefrontPageAppDto
{
    /// <summary>Name of the store.</summary>
    public string StoreTitle { get; set; }

    /// <summary>Logo of the organization.</summary>
    public string StoreLogoUrl { get; set; }

    /// <summary>True when the store's list page is open to the reader.</summary>
    public bool IsStoreListed { get; set; }

    /// <summary>True when the reader is a signed in member.</summary>
    public bool IsMember { get; set; }

    /// <summary>Description.</summary>
    public string Description { get; set; }

    /// <summary>Addresses of the screenshots.</summary>
    public List<string> Screenshots { get; set; } = [];

    /// <summary>Package name.</summary>
    public string PackageName { get; set; }

    /// <summary>Version code.</summary>
    public long VersionCode { get; set; }

    /// <summary>SHA-256 of the file.</summary>
    public string Sha256 { get; set; }

    /// <summary>SHA-256 of the signing certificate.</summary>
    public string Signer { get; set; }

    /// <summary>The offered version and the ones before it, newest first.</summary>
    public List<StorefrontPageReleaseDto> Releases { get; set; } = [];
}

/// <summary>
/// A version in the history of an app page.
/// </summary>
public class StorefrontPageReleaseDto
{
    /// <summary>Version name.</summary>
    public string VersionName { get; set; }

    /// <summary>What is new.</summary>
    public string Notes { get; set; }

    /// <summary>When it was published.</summary>
    public DateTime PublishedDate { get; set; }
}

/// <summary>
/// A download from the own store.
/// </summary>
public class StorefrontDownloadDto
{
    /// <summary>Address of the file; works for an hour.</summary>
    public string Url { get; set; }

    /// <summary>File name.</summary>
    public string FileName { get; set; }

    /// <summary>Size in bytes.</summary>
    public long Size { get; set; }

    /// <summary>SHA-256 of the file.</summary>
    public string Sha256 { get; set; }
}
