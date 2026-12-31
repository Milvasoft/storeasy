using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using Storeasy.Domain.Intake;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Storefronts;

/// <summary>
/// A package published in the organization's own store. The package stays in the build intake; while a release uses it,
/// neither the retention nor a member deletes it.
/// </summary>
[Table(TableNames.StorefrontReleases)]
[Index(nameof(StorefrontAppId), nameof(VersionCode), IsUnique = true)]
[Index(nameof(ArtifactSessionId), IsUnique = true)]
[Index(nameof(OrganizationId))]
public class StorefrontRelease : CreationAuditableEntity<int>
{
    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App of the store it belongs to.
    /// </summary>
    public int StorefrontAppId { get; set; }

    /// <summary>
    /// The intake session that holds the package.
    /// </summary>
    public long ArtifactSessionId { get; set; }

    /// <summary>
    /// Version name.
    /// </summary>
    [MaxLength(100)]
    public string VersionName { get; set; }

    /// <summary>
    /// Version code: phones install only a higher one as an update.
    /// </summary>
    public long VersionCode { get; set; }

    /// <summary>
    /// Lowest Android API level it runs on.
    /// </summary>
    public int? MinSdk { get; set; }

    /// <summary>
    /// SHA-256 of the certificates it is signed with, and of the ones a rotated key replaced.
    /// </summary>
    public List<string> Signers { get; set; } = [];

    /// <summary>
    /// What is new.
    /// </summary>
    [MaxLength(StorefrontRules.TextMaxLength)]
    public string Notes { get; set; }

    /// <summary>
    /// When it was published.
    /// </summary>
    public DateTime PublishedDate { get; set; }

    /// <summary>
    /// Who published it.
    /// </summary>
    [MaxLength(256)]
    public string PublishedByUserName { get; set; }

    /// <summary>
    /// App navigation.
    /// </summary>
    [ForeignKey(nameof(StorefrontAppId))]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public virtual StorefrontApp StorefrontApp { get; set; }

    /// <summary>
    /// Package navigation.
    /// </summary>
    [ForeignKey(nameof(ArtifactSessionId))]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public virtual ArtifactSession ArtifactSession { get; set; }
}
