using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete;
using Storeasy.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// One day of sales of one product of one store connection in one country and currency, read from the store's sales
/// reports (App Store Connect Sales and Trends, Google Play sales and earnings reports). Amounts stay in the report's
/// currencies; the dashboard converts them with <see cref="ExchangeRate"/>. Text keys are empty rather than null, so the
/// unique key also guards two reads of the same day running at once.
/// </summary>
[Table(TableNames.RevenueDays)]
[Index(nameof(OrganizationId), nameof(Date))]
[Index(nameof(StoreConnectionId), nameof(Date))]
[Index(nameof(AppId), nameof(Date))]
[Index(nameof(StoreConnectionId), nameof(Date), nameof(Country), nameof(ProductType), nameof(AppExternalId), nameof(Sku), nameof(CustomerCurrency), nameof(ProceedsCurrency), nameof(Estimated), IsUnique = true)]
public class RevenueDay : BaseEntity<long>
{
    /// <summary>
    /// Maximum length of <see cref="Sku"/>.
    /// </summary>
    public const int SkuMaxLength = 200;

    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Store connection whose report it came from.
    /// </summary>
    public int StoreConnectionId { get; set; }

    /// <summary>
    /// Store.
    /// </summary>
    public StoreKind Store { get; set; }

    /// <summary>
    /// storeasy app, when the product belongs to a linked store record.
    /// </summary>
    public int? AppId { get; set; }

    /// <summary>
    /// Store record, when linked.
    /// </summary>
    public int? StoreAppId { get; set; }

    /// <summary>
    /// The app's store id (Apple Identifier of the app, or the Play package name).
    /// </summary>
    [MaxLength(SkuMaxLength)]
    public string AppExternalId { get; set; }

    /// <summary>
    /// The product's SKU (the app's SKU, an in-app purchase's product id).
    /// </summary>
    [MaxLength(SkuMaxLength)]
    public string Sku { get; set; }

    /// <summary>
    /// What was sold.
    /// </summary>
    public RevenueProductType ProductType { get; set; }

    /// <summary>
    /// Sales day.
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// ISO 3166 country code of the buyer.
    /// </summary>
    [MaxLength(2)]
    public string Country { get; set; }

    /// <summary>
    /// Units sold (refunds negative).
    /// </summary>
    public long Units { get; set; }

    /// <summary>
    /// Currency the customers paid in.
    /// </summary>
    [MaxLength(3)]
    public string CustomerCurrency { get; set; }

    /// <summary>
    /// What the customers paid, without tax where the report says so.
    /// </summary>
    [Column(TypeName = "numeric(18,4)")]
    public decimal CustomerAmount { get; set; }

    /// <summary>
    /// Currency of the proceeds.
    /// </summary>
    [MaxLength(3)]
    public string ProceedsCurrency { get; set; }

    /// <summary>
    /// What the developer earns after the store's commission and taxes.
    /// </summary>
    [Column(TypeName = "numeric(18,4)")]
    public decimal ProceedsAmount { get; set; }

    /// <summary>
    /// Whether the proceeds are estimated (Google Play sales before the month's earnings report).
    /// </summary>
    public bool Estimated { get; set; }
}
