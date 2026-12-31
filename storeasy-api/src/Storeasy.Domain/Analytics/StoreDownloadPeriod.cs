using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete;
using Storeasy.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// First time downloads of one app in one closed period (a month, or a year of old App Store reports), kept for good: the
/// daily rows are deleted after <see cref="StoreMetricRules.RetentionMonths"/> months, and a store's history goes back
/// further than them. The periods of an app never overlap; the days after its last period are counted from the daily rows.
/// The app is named by its store id, so an app linked later finds its history.
/// </summary>
[Table(TableNames.StoreDownloadPeriods)]
[Index(nameof(OrganizationId), nameof(Store), nameof(AppExternalId), nameof(From), IsUnique = true)]
public class StoreDownloadPeriod : BaseEntity<long>
{
    /// <summary>
    /// Column length of <see cref="AppExternalId"/>.
    /// </summary>
    public const int ExternalIdMaxLength = 200;

    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Store.
    /// </summary>
    public StoreKind Store { get; set; }

    /// <summary>
    /// The app's id in the store (Apple Identifier, Play package name, product or item id).
    /// </summary>
    [Required]
    [MaxLength(ExternalIdMaxLength)]
    public string AppExternalId { get; set; }

    /// <summary>
    /// First day.
    /// </summary>
    public DateOnly From { get; set; }

    /// <summary>
    /// Last day.
    /// </summary>
    public DateOnly To { get; set; }

    /// <summary>
    /// First time downloads in the period.
    /// </summary>
    public long Downloads { get; set; }

    /// <summary>
    /// UTC instant the row was last written.
    /// </summary>
    public DateTime UpdatedDate { get; set; }
}
