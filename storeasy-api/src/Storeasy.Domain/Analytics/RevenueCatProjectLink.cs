using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// The RevenueCat project of a storeasy app (at most one per app).
/// </summary>
[Table(TableNames.RevenueCatProjectLinks)]
[Index(nameof(AppId), IsUnique = true)]
[Index(nameof(OrganizationId))]
[Index(nameof(ConnectionId))]
public class RevenueCatProjectLink : AuditableEntity<int>
{
    /// <summary>
    /// Maximum length of the short text columns.
    /// </summary>
    public const int ShortMaxLength = 200;

    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// storeasy app.
    /// </summary>
    public int AppId { get; set; }

    /// <summary>
    /// RevenueCat connection whose key reaches the project.
    /// </summary>
    public int ConnectionId { get; set; }

    /// <summary>
    /// RevenueCat project id.
    /// </summary>
    [MaxLength(ShortMaxLength)]
    public string ProjectId { get; set; }

    /// <summary>
    /// Project name.
    /// </summary>
    [MaxLength(ShortMaxLength)]
    public string ProjectName { get; set; }

    /// <summary>
    /// When the metrics were last read.
    /// </summary>
    public DateTime? SyncedDate { get; set; }

    /// <summary>
    /// Why the last read failed.
    /// </summary>
    [MaxLength(500)]
    public string SyncError { get; set; }
}
