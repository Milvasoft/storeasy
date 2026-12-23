using Storeasy.Application.Utils.Analytics;
using System.Globalization;

namespace Storeasy.Application.Utils.Revenue;

/// <summary>
/// The subscriptions of one product in one pair of currencies at the end of a day.
/// </summary>
/// <param name="AppExternalId">Apple Identifier of the app.</param>
/// <param name="SubscriptionId">Apple Identifier of the subscription.</param>
/// <param name="SubscriptionName">Name of the subscription.</param>
/// <param name="Duration">Standard duration as written.</param>
/// <param name="CustomerCurrency">Currency of the customer price.</param>
/// <param name="ProceedsCurrency">Currency of the proceeds.</param>
/// <param name="Active">Paid subscriptions at the standard price.</param>
/// <param name="Trials">Free trials of every offer kind.</param>
/// <param name="PaidOffers">Pay up front and pay as you go offers of every offer kind.</param>
/// <param name="MarketingOptIns">Marketing opt-in bonus periods.</param>
/// <param name="BillingRetry">Subscriptions in billing retry.</param>
/// <param name="GracePeriod">Subscriptions in the billing grace period.</param>
/// <param name="Priced">Part of <paramref name="Active"/> the monthly amounts cover.</param>
/// <param name="MonthlyProceeds">Proceeds of the priced subscriptions per month.</param>
/// <param name="MonthlySales">Customer price of the priced subscriptions per month.</param>
public sealed record SubscriptionLine(string AppExternalId,
                                      string SubscriptionId,
                                      string SubscriptionName,
                                      string Duration,
                                      string CustomerCurrency,
                                      string ProceedsCurrency,
                                      long Active,
                                      long Trials,
                                      long PaidOffers,
                                      long MarketingOptIns,
                                      long BillingRetry,
                                      long GracePeriod,
                                      long Priced,
                                      decimal MonthlyProceeds,
                                      decimal MonthlySales);

/// <summary>
/// How often one subscription event happened to one product.
/// </summary>
/// <param name="AppExternalId">Apple Identifier of the app.</param>
/// <param name="SubscriptionId">Apple Identifier of the subscription.</param>
/// <param name="SubscriptionName">Name of the subscription.</param>
/// <param name="Event">Event as Apple names it.</param>
/// <param name="OfferType">Offer pricing, empty without an offer.</param>
/// <param name="Paid">Whether there was a paid period before.</param>
/// <param name="Quantity">Number of events.</param>
public sealed record SubscriptionEventLine(string AppExternalId, string SubscriptionId, string SubscriptionName, string Event, string OfferType, bool Paid, long Quantity);

/// <summary>
/// Parses the App Store Connect Subscription and Subscription Event reports (<c>SUMMARY</c>, <c>DAILY</c>, version 1_3,
/// gzip, tab separated; developer.apple.com/help/app-store-connect/reference/reporting/subscription-report and
/// subscription-event-report). Columns are found by header name. The Subscription report is a state at the end of the day:
/// one row per product, price, country and device, with a column per kind of subscription. Its price and proceeds are those of
/// one subscription for its standard duration, so only standard price subscriptions become a monthly amount; offers have a
/// price of their own the report does not tell the period of.
/// </summary>
public static class SubscriptionReports
{
    /// <summary>
    /// Current version of both reports (App Store Connect API, <c>GET /v1/salesReports</c>; 1_2 is no longer available).
    /// </summary>
    public const string Version = "1_3";

    /// <summary>
    /// The offer pricing of a free trial.
    /// </summary>
    public const string FreeTrial = "Free Trial";

    private const decimal _daysPerMonth = 365m / 12;

    /// <summary>
    /// Parses a Subscription report and adds up rows of the same product and currencies.
    /// </summary>
    public static List<SubscriptionLine> ParseSubscriptions(string text)
    {
        var table = DelimitedText.Parse(text ?? string.Empty);

        if (table.Rows.Count == 0)
            return [];

        var app = SalesReports.Required(table, "App Apple ID");
        var subscription = SalesReports.Required(table, "Subscription Apple ID");
        var name = table.Column("Subscription Name");
        var duration = SalesReports.Required(table, "Standard Subscription Duration");
        var price = SalesReports.Required(table, "Customer Price");
        var customerCurrency = SalesReports.Required(table, "Customer Currency");
        var proceeds = SalesReports.Required(table, "Developer Proceeds");
        var proceedsCurrency = SalesReports.Required(table, "Proceeds Currency");
        var active = SalesReports.Required(table, "Active Standard Price Subscriptions");
        var optIns = table.Column("Marketing Opt-Ins");
        var retry = SalesReports.Required(table, "Billing Retry");
        var grace = table.Column("Grace Period");

        // One column per offer kind (introductory, promotional, offer code, win-back): every one with the pricing in its name.
        var trials = table.ColumnsContaining("Free Trial");
        List<int> paidOffers = [.. table.ColumnsContaining("Pay Up Front"), .. table.ColumnsContaining("Pay As You Go")];

        if (trials.Count == 0)
            throw new FormatException("The sales report has no 'Free Trial' column.");

        var lines = table.Rows.Select(row =>
        {
            var length = SalesReports.Blank(DelimitedText.Cell(row, duration));
            var months = Months(length);
            var count = DelimitedText.Count(row, active) ?? 0;
            var priced = months.HasValue ? count : 0;

            return new SubscriptionLine(DelimitedText.Cell(row, app) ?? string.Empty,
                                        DelimitedText.Cell(row, subscription) ?? string.Empty,
                                        SalesReports.Blank(DelimitedText.Cell(row, name)),
                                        length,
                                        SalesReports.Currency(DelimitedText.Cell(row, customerCurrency)) ?? string.Empty,
                                        SalesReports.Currency(DelimitedText.Cell(row, proceedsCurrency)) ?? string.Empty,
                                        count,
                                        trials.Sum(c => DelimitedText.Count(row, c) ?? 0),
                                        paidOffers.Sum(c => DelimitedText.Count(row, c) ?? 0),
                                        DelimitedText.Count(row, optIns) ?? 0,
                                        DelimitedText.Count(row, retry) ?? 0,
                                        DelimitedText.Count(row, grace) ?? 0,
                                        priced,
                                        priced == 0 ? 0 : priced * Math.Abs(SalesReports.Number(DelimitedText.Cell(row, proceeds))) / months.Value,
                                        priced == 0 ? 0 : priced * Math.Abs(SalesReports.Number(DelimitedText.Cell(row, price))) / months.Value);
        });

        return [.. lines.GroupBy(l => (l.AppExternalId, l.SubscriptionId, l.CustomerCurrency, l.ProceedsCurrency))
                        .Select(g => g.First() with
                        {
                            Active = g.Sum(l => l.Active),
                            Trials = g.Sum(l => l.Trials),
                            PaidOffers = g.Sum(l => l.PaidOffers),
                            MarketingOptIns = g.Sum(l => l.MarketingOptIns),
                            BillingRetry = g.Sum(l => l.BillingRetry),
                            GracePeriod = g.Sum(l => l.GracePeriod),
                            Priced = g.Sum(l => l.Priced),
                            MonthlyProceeds = Math.Round(g.Sum(l => l.MonthlyProceeds), 4),
                            MonthlySales = Math.Round(g.Sum(l => l.MonthlySales), 4),
                        })];
    }

    /// <summary>
    /// Parses a Subscription Event report and adds up rows of the same product and event.
    /// </summary>
    public static List<SubscriptionEventLine> ParseEvents(string text)
    {
        var table = DelimitedText.Parse(text ?? string.Empty);

        if (table.Rows.Count == 0)
            return [];

        var app = SalesReports.Required(table, "App Apple ID");
        var subscription = SalesReports.Required(table, "Subscription Apple ID");
        var name = table.Column("Subscription Name");
        var kind = SalesReports.Required(table, "Event");
        var offer = SalesReports.Required(table, "Subscription Offer Type");
        var periods = SalesReports.Required(table, "Consecutive Paid Periods");
        var quantity = SalesReports.Required(table, "Quantity");

        return [.. table.Rows.Select(row => new SubscriptionEventLine(DelimitedText.Cell(row, app) ?? string.Empty,
                                                                      DelimitedText.Cell(row, subscription) ?? string.Empty,
                                                                      SalesReports.Blank(DelimitedText.Cell(row, name)),
                                                                      DelimitedText.Cell(row, kind) ?? string.Empty,
                                                                      DelimitedText.Cell(row, offer) ?? string.Empty,
                                                                      DelimitedText.Count(row, periods) > 0,
                                                                      DelimitedText.Count(row, quantity) ?? 0))
                             .GroupBy(l => (l.AppExternalId, l.SubscriptionId, l.Event, l.OfferType, l.Paid))
                             .Select(g => g.First() with { Quantity = g.Sum(l => l.Quantity) })];
    }

    /// <summary>
    /// A standard duration ("7 Days", "1 Month", "3 Months", "1 Year") in months; null when it is not one.
    /// </summary>
    public static decimal? Months(string duration)
    {
        var parts = (duration ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length != 2 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var count) || count == 0)
            return null;

        return parts[1].ToUpperInvariant().TrimEnd('S') switch
        {
            "DAY" => count / _daysPerMonth,
            "WEEK" => count * 7 / _daysPerMonth,
            "MONTH" => count,
            "YEAR" => count * 12,
            _ => null,
        };
    }
}
