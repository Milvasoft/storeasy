using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// The subscriptions of one product on one day in one pair of currencies, from the App Store Connect Subscription report: a
/// state at the end of the day, never added up over days. Kept apart from <see cref="RevenueDay"/> and from
/// <see cref="RevenueCatSnapshot"/>, which describe the same purchases.
/// </summary>
[Table(TableNames.RevenueSubscriptionDays)]
[Index(nameof(OrganizationId), nameof(Date))]
[Index(nameof(StoreConnectionId), nameof(Date), nameof(AppExternalId), nameof(SubscriptionId), nameof(CustomerCurrency), nameof(ProceedsCurrency), IsUnique = true)]
public class RevenueSubscriptionDay : BaseEntity<long>
{
    /// <summary>
    /// Maximum length of <see cref="Duration"/>.
    /// </summary>
    public const int DurationMaxLength = 30;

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
    /// Standard duration as Apple writes it ("7 Days", "1 Month", "1 Year").
    /// </summary>
    [MaxLength(DurationMaxLength)]
    public string Duration { get; set; }

    /// <summary>
    /// Currency of the customer price.
    /// </summary>
    [Required]
    [MaxLength(3)]
    public string CustomerCurrency { get; set; }

    /// <summary>
    /// Currency of the proceeds.
    /// </summary>
    [Required]
    [MaxLength(3)]
    public string ProceedsCurrency { get; set; }

    /// <summary>
    /// Paid subscriptions at the standard price.
    /// </summary>
    public long ActiveSubscriptions { get; set; }

    /// <summary>
    /// Free trials: introductory, promotional, offer code and win-back offers.
    /// </summary>
    public long ActiveTrials { get; set; }

    /// <summary>
    /// Paid offers (pay up front, pay as you go): introductory, promotional, offer code and win-back offers.
    /// </summary>
    public long PaidOffers { get; set; }

    /// <summary>
    /// Marketing opt-in bonus periods (free).
    /// </summary>
    public long MarketingOptIns { get; set; }

    /// <summary>
    /// Subscriptions whose renewal payment the App Store keeps retrying.
    /// </summary>
    public long BillingRetry { get; set; }

    /// <summary>
    /// Subscriptions in the billing grace period.
    /// </summary>
    public long GracePeriod { get; set; }

    /// <summary>
    /// Part of <see cref="ActiveSubscriptions"/> whose price and duration are known, so <see cref="MonthlyProceeds"/> covers them.
    /// </summary>
    public long PricedSubscriptions { get; set; }

    /// <summary>
    /// Proceeds of the priced subscriptions per month, in <see cref="ProceedsCurrency"/>.
    /// </summary>
    [Column(TypeName = "numeric(18,4)")]
    public decimal MonthlyProceeds { get; set; }

    /// <summary>
    /// Customer price of the priced subscriptions per month, in <see cref="CustomerCurrency"/>.
    /// </summary>
    [Column(TypeName = "numeric(18,4)")]
    public decimal MonthlySales { get; set; }
}
