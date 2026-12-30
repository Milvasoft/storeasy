using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using Storeasy.Domain.Apps;
using Storeasy.Domain.JsonModels;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// A website the organization follows on the marketing screen, measured by one OpenPanel project. It belongs to an app, or
/// stands as a project of its own when it has none; an app may have several sites.
/// </summary>
[Table(TableNames.MarketingSites)]
[Index(nameof(OrganizationId), nameof(ProjectId), IsUnique = true)]
[Index(nameof(AppId))]
public class MarketingSite : AuditableEntity<int>
{
    /// <summary>
    /// Maximum length of <see cref="Name"/> and of the OpenPanel names and ids.
    /// </summary>
    public const int ShortMaxLength = 200;

    /// <summary>
    /// Maximum length of <see cref="Url"/> and <see cref="SyncError"/>.
    /// </summary>
    public const int LongMaxLength = 500;

    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// App the site belongs to; null for a site without a store app.
    /// </summary>
    public int? AppId { get; set; }

    /// <summary>
    /// Name shown on the marketing screen.
    /// </summary>
    [Required]
    [MaxLength(ShortMaxLength)]
    public string Name { get; set; }

    /// <summary>
    /// Address of the site; optional.
    /// </summary>
    [MaxLength(LongMaxLength)]
    public string Url { get; set; }

    /// <summary>
    /// OpenPanel project id.
    /// </summary>
    [Required]
    [MaxLength(ShortMaxLength)]
    public string ProjectId { get; set; }

    /// <summary>
    /// Project name in OpenPanel.
    /// </summary>
    [MaxLength(ShortMaxLength)]
    public string ProjectName { get; set; }

    /// <summary>
    /// Id of the OpenPanel organization that owns the project (part of its dashboard address).
    /// </summary>
    [MaxLength(ShortMaxLength)]
    public string ProjectOrganizationId { get; set; }

    /// <summary>
    /// Latest day with Google Search data; null while the project has none (Search Console not connected in OpenPanel).
    /// </summary>
    public DateOnly? SearchLatestDate { get; set; }

    /// <summary>
    /// When the visits were last read.
    /// </summary>
    public DateTime? SyncedDate { get; set; }

    /// <summary>
    /// Why the last read failed, in whole or in part.
    /// </summary>
    [MaxLength(LongMaxLength)]
    public string SyncError { get; set; }

    /// <summary>
    /// Where the visitors came from and what they searched for in the last 28 days.
    /// </summary>
    [Column(TypeName = "jsonb")]
    public SiteHighlights Highlights { get; set; }

    /// <summary>
    /// The app.
    /// </summary>
    [ForeignKey(nameof(AppId))]
    [DeleteBehavior(DeleteBehavior.SetNull)]
    public virtual App App { get; set; }
}
