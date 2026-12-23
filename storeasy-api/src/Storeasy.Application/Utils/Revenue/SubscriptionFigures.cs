using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Domain.Analytics;

namespace Storeasy.Application.Utils.Revenue;

/// <summary>
/// What a subscription event counts as on the dashboard.
/// </summary>
/// <param name="New">A first subscription without an offer.</param>
/// <param name="TrialStart">A free trial began, for a new or a returning subscriber.</param>
/// <param name="OfferStart">A first subscription with a paid offer or an opt-in bonus.</param>
/// <param name="TrialConversion">A free trial became a standard price subscription.</param>
/// <param name="Renewal">A renewal, also one recovered from billing retry or the grace period.</param>
/// <param name="Cancellation">A subscription ended.</param>
/// <param name="Reactivation">A former subscriber came back.</param>
/// <param name="Refund">A refund.</param>
public readonly record struct SubscriptionEventKind(bool New, bool TrialStart, bool OfferStart, bool TrialConversion, bool Renewal, bool Cancellation, bool Reactivation, bool Refund);

/// <summary>
/// Builds the App Store subscription figures of a period from the stored daily rows (pure, unit tested). Counts are a state:
/// they come from the latest report day of each connection, and are never added up over days. Events are added up over the
/// period.
/// </summary>
public static class SubscriptionFigures
{
    /// <summary>
    /// Days a state is looked back for (Apple publishes a day or two late).
    /// </summary>
    public const int LookBackDays = 7;

    /// <summary>
    /// What an event of the Subscription Event report counts as, from Apple's name of it
    /// (developer.apple.com/help/app-store-connect/reference/reporting/subscription-events). Names that count as nothing
    /// (upgrades, changes between offers, entering billing retry) are still listed by name.
    /// </summary>
    public static SubscriptionEventKind Classify(string name, string offerType)
    {
        var text = (name ?? string.Empty).Trim().ToUpperInvariant();
        var trial = string.Equals(offerType?.Trim(), SubscriptionReports.FreeTrial, StringComparison.OrdinalIgnoreCase);
        var reactivation = Starts(text, "REACTIVAT");
        var start = Starts(text, "START ") || text == "OPT-IN";
        var cancellation = Starts(text, "CANCEL");
        var retry = Starts(text, "BILLING RETRY");
        var toStandard = Starts(text, "PAID SUBSCRIPTION FROM") || (HasPlanChange(text) && (Ends(text, "FROM INTRODUCTORY OFFER") || Ends(text, "FROM OPT-IN")));
        var recovered = !cancellation && !retry && (Has(text, "FROM BILLING RETRY") || Has(text, "FROM GRACE PERIOD") || Has(text, "FROM BILLING GRACE PERIOD"));

        return new SubscriptionEventKind(New: text == "SUBSCRIBE",
                                         TrialStart: trial && (start || reactivation),
                                         OfferStart: start && !trial,
                                         TrialConversion: trial && toStandard,
                                         Renewal: recovered || text == "WIN-BACK OFFER RENEWAL" || (Starts(text, "RENEW") && !Starts(text, "RENEWAL EXTENSION")),
                                         Cancellation: cancellation,
                                         Reactivation: reactivation,
                                         Refund: Starts(text, "REFUND"));
    }

    /// <summary>
    /// The figures of a period: the total of every app, or of <paramref name="appId"/>, with its products and events (null
    /// without any), and each app's without that detail (rows of an app storeasy does not know are under key 0).
    /// </summary>
    /// <param name="days">State rows of the <see cref="LookBackDays"/> before the period (to compare with) and at its end, of every app.</param>
    /// <param name="events">Events of the period.</param>
    /// <param name="appId">One app.</param>
    /// <param name="rates">Rates.</param>
    /// <param name="currency">Reporting currency.</param>
    /// <param name="from">First day.</param>
    /// <param name="to">Last day.</param>
    /// <returns></returns>
    public static (SubscriptionFiguresDto Total, Dictionary<int, SubscriptionFiguresDto> ByApp) Build(IReadOnlyCollection<RevenueSubscriptionDay> days,
                                                                                                      IReadOnlyCollection<RevenueSubscriptionEvent> events,
                                                                                                      int? appId,
                                                                                                      ExchangeRates rates,
                                                                                                      string currency,
                                                                                                      DateOnly from,
                                                                                                      DateOnly to)
    {
        // The latest day is picked per connection before splitting by app: an app missing on it has no subscriptions left.
        var allNow = Latest(days, to.AddDays(-LookBackDays), to);
        var allBefore = Latest(days, from.AddDays(-LookBackDays), from.AddDays(-1));
        DateOnly? date = allNow.Count == 0 ? null : allNow.Max(d => d.Date);
        var now = allNow.Where(d => appId == null || d.AppId == appId).ToList();
        var before = allBefore.Where(d => appId == null || d.AppId == appId).ToList();
        var mine = events.Where(e => appId == null || e.AppId == appId).ToList();
        var byApp = now.Concat(before).Select(d => d.AppId ?? 0).Concat(mine.Select(e => e.AppId ?? 0)).Distinct()
                       .ToDictionary(id => id, id => Build(date,
                                                           [.. now.Where(d => (d.AppId ?? 0) == id)],
                                                           [.. before.Where(d => (d.AppId ?? 0) == id)],
                                                           [.. mine.Where(e => (e.AppId ?? 0) == id)],
                                                           rates,
                                                           currency,
                                                           detail: false));

        return (Build(date, now, before, mine, rates, currency, detail: true), byApp);
    }

    private static SubscriptionFiguresDto Build(DateOnly? date, List<RevenueSubscriptionDay> now, List<RevenueSubscriptionDay> before, IReadOnlyCollection<RevenueSubscriptionEvent> events, ExchangeRates rates, string currency, bool detail)
    {
        if (now.Count == 0 && before.Count == 0 && events.Count == 0)
            return null;

        var kinds = events.Select(e => (Event: e, Kind: Classify(e.Event, e.OfferType))).ToList();
        long Count(Func<(RevenueSubscriptionEvent Event, SubscriptionEventKind Kind), bool> of) => kinds.Where(of).Sum(k => k.Event.Quantity);

        var trialStarts = Count(k => k.Kind.TrialStart);
        var conversions = Count(k => k.Kind.TrialConversion);
        var cancellations = Count(k => k.Kind.Cancellation && k.Event.Paid);
        var paying = before.Sum(d => d.ActiveSubscriptions + d.PaidOffers);
        var (mrr, sales, covered) = Monthly(now, rates, currency);

        return new SubscriptionFiguresDto
        {
            Date = date,
            ActiveSubscriptions = now.Sum(d => d.ActiveSubscriptions),
            PreviousActiveSubscriptions = before.Count == 0 ? null : before.Sum(d => d.ActiveSubscriptions),
            ActiveTrials = now.Sum(d => d.ActiveTrials),
            PaidOffers = now.Sum(d => d.PaidOffers),
            MarketingOptIns = now.Sum(d => d.MarketingOptIns),
            BillingRetry = now.Sum(d => d.BillingRetry),
            GracePeriod = now.Sum(d => d.GracePeriod),
            MrrProceeds = covered > 0 ? mrr : null,
            MrrSales = covered > 0 ? sales : null,
            MrrSubscriptions = covered,
            NewSubscriptions = Count(k => k.Kind.New),
            TrialStarts = trialStarts,
            OfferStarts = Count(k => k.Kind.OfferStart),
            TrialConversions = conversions,
            TrialConversion = trialStarts > 0 ? Math.Round((double)conversions / trialStarts, 4) : null,
            Renewals = Count(k => k.Kind.Renewal),
            Cancellations = cancellations,
            TrialCancellations = Count(k => k.Kind.Cancellation && !k.Event.Paid),
            Reactivations = Count(k => k.Kind.Reactivation),
            Refunds = Count(k => k.Kind.Refund),
            Churn = paying > 0 ? Math.Round((double)cancellations / paying, 4) : null,
            Events = !detail ? [] : [.. events.GroupBy(e => e.Event, StringComparer.OrdinalIgnoreCase)
                                              .Select(g => new SubscriptionEventDto { Name = g.Key, Quantity = g.Sum(e => e.Quantity) })
                                              .OrderByDescending(e => e.Quantity).ThenBy(e => e.Name, StringComparer.Ordinal)],
            Products = !detail ? [] : [.. now.GroupBy(d => (d.AppExternalId, d.SubscriptionId))
                                             .Select(g => Product([.. g], rates, currency))
                                             .OrderByDescending(p => p.ActiveSubscriptions).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)],
        };
    }

    private static SubscriptionProductDto Product(List<RevenueSubscriptionDay> rows, ExchangeRates rates, string currency)
    {
        var (mrr, sales, covered) = Monthly(rows, rates, currency);

        return new SubscriptionProductDto
        {
            Id = rows[0].SubscriptionId,
            Name = rows[0].SubscriptionName,
            AppId = rows[0].AppId,
            Duration = rows[0].Duration,
            ActiveSubscriptions = rows.Sum(d => d.ActiveSubscriptions),
            ActiveTrials = rows.Sum(d => d.ActiveTrials),
            PaidOffers = rows.Sum(d => d.PaidOffers),
            BillingRetry = rows.Sum(d => d.BillingRetry),
            GracePeriod = rows.Sum(d => d.GracePeriod),
            MrrProceeds = covered > 0 ? mrr : null,
            MrrSales = covered > 0 ? sales : null,
        };
    }

    /// <summary>
    /// Monthly proceeds and customer price in the reporting currency and the subscriptions they cover: a row counts only when
    /// both of its currencies have a rate, so the two amounts always describe the same subscriptions.
    /// </summary>
    private static (decimal Proceeds, decimal Sales, long Covered) Monthly(IEnumerable<RevenueSubscriptionDay> rows, ExchangeRates rates, string currency)
    {
        var converted = rows.Where(d => d.PricedSubscriptions > 0)
                            .Select(d => (Row: d, Proceeds: rates.Convert(d.MonthlyProceeds, d.ProceedsCurrency, currency, d.Date), Sales: rates.Convert(d.MonthlySales, d.CustomerCurrency, currency, d.Date)))
                            .Where(c => c.Proceeds.HasValue && c.Sales.HasValue)
                            .ToList();

        return (Math.Round(converted.Sum(c => c.Proceeds.Value), 2), Math.Round(converted.Sum(c => c.Sales.Value), 2), converted.Sum(c => c.Row.PricedSubscriptions));
    }

    /// <summary>
    /// The rows of each connection's latest day in a range.
    /// </summary>
    private static List<RevenueSubscriptionDay> Latest(IEnumerable<RevenueSubscriptionDay> days, DateOnly from, DateOnly to)
        => [.. days.Where(d => d.Date >= from && d.Date <= to)
                   .GroupBy(d => d.StoreConnectionId)
                   .SelectMany(g => g.GroupBy(d => d.Date).OrderByDescending(d => d.Key).First())];

    private static bool HasPlanChange(string text) => Starts(text, "UPGRADE") || Starts(text, "DOWNGRADE") || Starts(text, "CROSSGRADE");

    private static bool Starts(string text, string part) => text.StartsWith(part, StringComparison.Ordinal);

    private static bool Ends(string text, string part) => text.EndsWith(part, StringComparison.Ordinal);

    private static bool Has(string text, string part) => text.Contains(part, StringComparison.Ordinal);
}
