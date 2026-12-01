using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete;
using Storeasy.Domain.JsonModels;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// RevenueCat's overview metrics of an app's project on one day (MRR, active subscriptions and trials, new customers,
/// revenue of the last 28 days, in the currency asked for), and its daily revenue from the revenue chart.
/// </summary>
[Table(TableNames.RevenueCatSnapshots)]
[Index(nameof(AppId), nameof(Date), IsUnique = true)]
[Index(nameof(OrganizationId), nameof(Date))]
public class RevenueCatSnapshot : BaseEntity<long>
{
    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// storeasy app.
    /// </summary>
    public int AppId { get; set; }

    /// <summary>
    /// Day.
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// Currency of the amounts.
    /// </summary>
    [MaxLength(3)]
    public string Currency { get; set; }

    /// <summary>
    /// Revenue of the day from the revenue chart; null when RevenueCat gave none.
    /// </summary>
    [Column(TypeName = "numeric(18,4)")]
    public decimal? Revenue { get; set; }

    /// <summary>
    /// Whether the overview metrics were read on this day (later days of the chart carry only <see cref="Revenue"/>).
    /// </summary>
    public bool HasOverview { get; set; }

    /// <summary>
    /// Monthly recurring revenue.
    /// </summary>
    [Column(TypeName = "numeric(18,4)")]
    public decimal? Mrr { get; set; }

    /// <summary>
    /// Revenue of the last 28 days, as the overview gives it.
    /// </summary>
    [Column(TypeName = "numeric(18,4)")]
    public decimal? Revenue28Days { get; set; }

    /// <summary>
    /// Active paid subscriptions.
    /// </summary>
    public long? ActiveSubscriptions { get; set; }

    /// <summary>
    /// Active trials.
    /// </summary>
    public long? ActiveTrials { get; set; }

    /// <summary>
    /// New customers of the last 28 days.
    /// </summary>
    public long? NewCustomers { get; set; }

    /// <summary>
    /// Every overview metric as RevenueCat named it.
    /// </summary>
    [Column(TypeName = "jsonb")]
    public List<RevenueCatMetric> Metrics { get; set; } = [];
}
