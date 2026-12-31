using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Storefronts;

/// <summary>
/// An app in the organization's own store: what its page shows and which release is downloaded.
/// </summary>
[Table(TableNames.StorefrontApps)]
[Index(nameof(AppId), IsUnique = true)]
[Index(nameof(StorefrontId), nameof(Slug), IsUnique = true)]
[Index(nameof(OrganizationId))]
public class StorefrontApp : AuditableEntity<int>
{
    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Store it is in.
    /// </summary>
    public int StorefrontId { get; set; }

    /// <summary>
    /// The storeasy app; it may have no record in any other store.
    /// </summary>
    public int AppId { get; set; }

    /// <summary>
    /// Address of the app in the store (<c>/store/{store}/{slug}</c>); set once, links keep working.
    /// </summary>
    [Required]
    [MaxLength(StorefrontRules.SlugMaxLength)]
    public string Slug { get; set; }

    /// <summary>
    /// Name on the page.
    /// </summary>
    [Required]
    [MaxLength(StorefrontRules.TitleMaxLength)]
    public string Name { get; set; }

    /// <summary>
    /// One line under the name.
    /// </summary>
    [MaxLength(StorefrontRules.SummaryMaxLength)]
    public string Summary { get; set; }

    /// <summary>
    /// Description on the page.
    /// </summary>
    [MaxLength(StorefrontRules.TextMaxLength)]
    public string Description { get; set; }

    /// <summary>
    /// Who finds it.
    /// </summary>
    public StorefrontVisibility Visibility { get; set; } = StorefrontVisibility.Public;

    /// <summary>
    /// Key in the link of an app only people with the link open. Members read it to share it, so it is stored as it is.
    /// </summary>
    [Required]
    [MaxLength(64)]
    public string ShareKey { get; set; }

    /// <summary>
    /// Object key of the uploaded icon; null shows the app's store icon.
    /// </summary>
    [MaxLength(512)]
    public string IconKey { get; set; }

    /// <summary>
    /// Assets of the screenshots, in their order.
    /// </summary>
    public List<long> ScreenshotAssetIds { get; set; } = [];

    /// <summary>
    /// Package name of its releases; set by the first one.
    /// </summary>
    [MaxLength(255)]
    public string PackageName { get; set; }

    /// <summary>
    /// The release people download; null while nothing is published.
    /// </summary>
    public int? CurrentReleaseId { get; set; }

    /// <summary>
    /// Store navigation.
    /// </summary>
    [ForeignKey(nameof(StorefrontId))]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public virtual Storefront Storefront { get; set; }

    /// <summary>
    /// App navigation.
    /// </summary>
    [ForeignKey(nameof(AppId))]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public virtual App App { get; set; }

    /// <summary>
    /// Published releases.
    /// </summary>
    public virtual List<StorefrontRelease> Releases { get; set; }
}
