using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete;
using Storeasy.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// The sales report reading of one store connection: its state and how far it has read.
/// </summary>
[Table(TableNames.RevenueFeeds)]
[Index(nameof(StoreConnectionId), IsUnique = true)]
[Index(nameof(OrganizationId))]
public class RevenueFeed : BaseEntity<int>
{
    /// <summary>
    /// Maximum length of <see cref="LastError"/>.
    /// </summary>
    public const int ErrorMaxLength = 1000;

    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Store connection.
    /// </summary>
    public int StoreConnectionId { get; set; }

    /// <summary>
    /// Store.
    /// </summary>
    public StoreKind Store { get; set; }

    /// <summary>
    /// State of the reading.
    /// </summary>
    public MetricFeedStatus Status { get; set; }

    /// <summary>
    /// Last read attempt.
    /// </summary>
    public DateTime? LastFetchedDate { get; set; }

    /// <summary>
    /// Last successful read.
    /// </summary>
    public DateTime? LastSucceededDate { get; set; }

    /// <summary>
    /// Earliest sales day read.
    /// </summary>
    public DateOnly? EarliestDataDate { get; set; }

    /// <summary>
    /// Latest sales day read.
    /// </summary>
    public DateOnly? LatestDataDate { get; set; }

    /// <summary>
    /// Why the last read failed or what it needs.
    /// </summary>
    [MaxLength(ErrorMaxLength)]
    public string LastError { get; set; }

    /// <summary>
    /// Last day the App Store subscription reports were asked for; null before their first read. Kept apart from the sales
    /// report, so an account without subscriptions stays quiet and a connection read before gets its own backfill.
    /// </summary>
    public DateOnly? SubscriptionReadDate { get; set; }

    /// <summary>
    /// Latest day with an App Store subscription report; null when the account has none.
    /// </summary>
    public DateOnly? SubscriptionLatestDate { get; set; }

    /// <summary>
    /// Why the last read of the subscription reports failed; the sales report is not affected.
    /// </summary>
    [MaxLength(ErrorMaxLength)]
    public string SubscriptionError { get; set; }

    /// <summary>
    /// App Store: last day of the closed periods whose downloads are kept in <see cref="StoreDownloadPeriod"/>. Null before
    /// the yearly and monthly sales reports were read.
    /// </summary>
    public DateOnly? DownloadsReadThrough { get; set; }

    /// <summary>
    /// Job of the last read.
    /// </summary>
    public long? LastJobId { get; set; }
}
