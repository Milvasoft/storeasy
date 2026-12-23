using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// How often one subscription event happened to one product on one day, from the App Store Connect Subscription Event
/// report. The event keeps Apple's name; what it counts as is decided when it is shown.
/// </summary>
[Table(TableNames.RevenueSubscriptionEvents)]
[Index(nameof(OrganizationId), nameof(Date))]
[Index(nameof(StoreConnectionId), nameof(Date), nameof(AppExternalId), nameof(SubscriptionId), nameof(Event), nameof(OfferType), nameof(Paid), IsUnique = true)]
public class RevenueSubscriptionEvent : BaseEntity<long>
{
    /// <summary>
    /// Maximum length of <see cref="Event"/>.
    /// </summary>
    public const int EventMaxLength = 100;

    /// <summary>
    /// Maximum length of <see cref="OfferType"/>.
    /// </summary>
    public const int OfferTypeMaxLength = 50;

    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Store connection whose report it came from.
    /// </summary>
    public int StoreConnectionId { get; set; }

    /// <summary>
    /// storeasy app, when the app is a linked store record.
    /// </summary>
    public int? AppId { get; set; }

    /// <summary>
    /// Store record, when linked.
    /// </summary>
    public int? StoreAppId { get; set; }

    /// <summary>
    /// Apple Identifier of the app.
    /// </summary>
    [Required]
    [MaxLength(RevenueDay.SkuMaxLength)]
    public string AppExternalId { get; set; }

    /// <summary>
    /// Apple Identifier of the subscription.
    /// </summary>
    [Required]
    [MaxLength(RevenueDay.SkuMaxLength)]
    public string SubscriptionId { get; set; }

    /// <summary>
    /// Name of the subscription.
    /// </summary>
    [MaxLength(RevenueDay.SkuMaxLength)]
    public string SubscriptionName { get; set; }

    /// <summary>
    /// Report day.
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// Event as Apple names it ("Subscribe", "Renew", "Cancel").
    /// </summary>
    [Required]
    [MaxLength(EventMaxLength)]
    public string Event { get; set; }

    /// <summary>
    /// Offer pricing of the event ("Free Trial", "Pay Up Front", "Pay As You Go"); empty without an offer.
    /// </summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(OfferTypeMaxLength)]
    public string OfferType { get; set; }

    /// <summary>
    /// Whether the subscription had at least one paid period (Consecutive Paid Periods above zero).
    /// </summary>
    public bool Paid { get; set; }

    /// <summary>
    /// Number of events.
    /// </summary>
    public long Quantity { get; set; }
}
