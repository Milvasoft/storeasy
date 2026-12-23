using FluentAssertions;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Domain.Analytics;

namespace Storeasy.UnitTests.UtilsTests;

[Trait("Utils Unit Tests", "App Store subscription reports: parsing by header name, months, Apple's event names, and the figures of a period.")]
public class SubscriptionReportsTests
{
    private const string _header = "App Name\tApp Apple ID\tSubscription Name\tSubscription Apple ID\tSubscription Group ID\tStandard Subscription Duration\tSubscription Offer Name\tPromotional Offer ID\tCustomer Price\tCustomer Currency\tDeveloper Proceeds\tProceeds Currency\tPreserved Pricing\tProceeds Reason\tClient\tDevice\tState\tCountry\tActive Standard Price Subscriptions\tActive Free Trial Introductory Offer Subscriptions\tActive Pay Up Front Introductory Offer Subscriptions\tActive Pay as You Go Introductory Offer Subscriptions\tFree Trial Promotional Offer Subscriptions\tPay Up Front Promotional Offer Subscriptions\tPay As You Go Promotional Offer Subscriptions\tFree Trial Offer Code Subscriptions\tPay Up Front Offer Code Subscriptions\tPay As You Go Offer Code Subscriptions\tMarketing Opt-Ins\tBilling Retry\tGrace Period\tSubscribers\tFree Trial Win-Back Offers\tPay Up Front Win-Back Offers\tPay As You Go Win-Back Offers";

    private static readonly DateOnly _day = new(2026, 11, 30);
    private static readonly ExchangeRates _rates = new([new EuroRate(_day.AddDays(-3), "USD", 1.1m)]);

    private static string Row(string id, string duration, string price, string proceeds, int active, string counts = "0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t\t0\t0\t0", string country = "US")
        => $"Mola\t1234567890\tPro {id}\t{id}\t21\t{duration}\t\t\t{price}\tUSD\t{proceeds}\tUSD\t\t\t\tiPhone\t\t{country}\t{active}\t{counts}";

    private static RevenueSubscriptionDay Day(int? appId, DateOnly date, long active, long paidOffers = 0, string currency = "USD", decimal monthly = 0, int connection = 1)
        => new() { StoreConnectionId = connection, AppId = appId, AppExternalId = $"{appId}", SubscriptionId = $"{appId}-{currency}", SubscriptionName = "Pro", Date = date, CustomerCurrency = currency, ProceedsCurrency = currency, ActiveSubscriptions = active, PaidOffers = paidOffers, PricedSubscriptions = active, MonthlyProceeds = monthly, MonthlySales = monthly * 2 };

    private static RevenueSubscriptionEvent Event(int? appId, string name, long quantity, string offerType = "", bool paid = true)
        => new() { AppId = appId, Event = name, OfferType = offerType, Paid = paid, Quantity = quantity };

    [Fact]
    public void Subscriptions_ShouldAddUpDevicesCountriesAndOfferKinds_AndBringPricesToAMonth()
    {
        var report = string.Join('\n',
                                 _header,
                                 Row("66001", "1 Month", "11.99", "8.40", 364, "48\t10\t1\t2\t3\t4\t5\t6\t7\t8\t23\t2\t\t1\t1\t1"),
                                 Row("66001", "1 Month", "11.99", "10.20", 208, country: "CA"),
                                 Row("66002", "1 Year", "120.00", "84.00", 10),
                                 Row("66003", "7 Days", "7.00", "4.90", 12),
                                 Row("66004", "Lifetime", "99.00", "70.00", 3));

        var lines = SubscriptionReports.ParseSubscriptions(report);

        lines.Should().HaveCount(4);
        var monthly = lines.Single(l => l.SubscriptionId == "66001");
        monthly.Should().BeEquivalentTo(new { AppExternalId = "1234567890", Active = 572L, Trials = 48L + 2 + 5 + 1, PaidOffers = 10L + 1 + 3 + 4 + 6 + 7 + 1 + 1, MarketingOptIns = 8L, BillingRetry = 23L, GracePeriod = 2L, Priced = 572L }, o => o.ExcludingMissingMembers());
        monthly.MonthlyProceeds.Should().Be(364 * 8.40m + 208 * 10.20m, "offers and trials are not part of the monthly amount");
        lines.Single(l => l.SubscriptionId == "66002").MonthlyProceeds.Should().Be(70m);
        lines.Single(l => l.SubscriptionId == "66003").MonthlySales.Should().BeApproximately(12 * 365m / 12, 0.001m);
        lines.Single(l => l.SubscriptionId == "66004").Should().BeEquivalentTo(new { Active = 3L, Priced = 0L, MonthlyProceeds = 0m }, o => o.ExcludingMissingMembers(), "an unknown duration has no monthly amount");
    }

    [Fact]
    public void Reports_ShouldFailLoudlyWithoutAColumn_AndReadAnEmptyOne()
    {
        var subscriptions = () => SubscriptionReports.ParseSubscriptions("App Apple ID\tSubscription Apple ID\n1\t2\n");
        var events = () => SubscriptionReports.ParseEvents("App Apple ID\tSubscription Apple ID\n1\t2\n");

        subscriptions.Should().Throw<FormatException>().WithMessage("*Standard Subscription Duration*");
        events.Should().Throw<FormatException>().WithMessage("*Event*");
        SubscriptionReports.ParseSubscriptions(null).Should().BeEmpty();
        SubscriptionReports.ParseEvents(string.Empty).Should().BeEmpty();
    }

    [Fact]
    public void Events_ShouldBeAddedUpByNameOfferAndPaidPeriods()
    {
        var report = "Event Date\tEvent\tApp Apple ID\tSubscription Name\tSubscription Apple ID\tSubscription Offer Type\tConsecutive Paid Periods\tQuantity\n"
                     + "2026-11-30\tRenew\t1\tPro\t66001\t\t2\t14\n"
                     + "2026-11-30\tRenew\t1\tPro\t66001\t\t3\t12\n"
                     + "2026-11-30\tCancel\t1\tPro\t66001\tFree Trial\t0\t3\n"
                     + "2026-11-30\tCancel\t1\tPro\t66001\t\t1\t2\n";

        SubscriptionReports.ParseEvents(report).Select(e => (e.Event, e.OfferType, e.Paid, e.Quantity))
                           .Should().BeEquivalentTo([("Renew", "", true, 26L), ("Cancel", "Free Trial", false, 3L), ("Cancel", "", true, 2L)]);
    }

    [Theory]
    [InlineData("1 Month", 1)]
    [InlineData("3 Months", 3)]
    [InlineData("1 Year", 12)]
    [InlineData("Month", null)]
    [InlineData("0 Days", null)]
    [InlineData(null, null)]
    public void Months_ShouldReadApplesDurations(string duration, int? months) => SubscriptionReports.Months(duration).Should().Be(months);

    [Theory]
    [InlineData("Subscribe", "", "New")]
    [InlineData("Start Introductory Offer", "Free Trial", "TrialStart")]
    [InlineData("Start Offer Code", "Pay Up Front", "OfferStart")]
    [InlineData("Opt-In", "", "OfferStart")]
    [InlineData("Paid Subscription from Introductory Offer", "Free Trial", "TrialConversion")]
    [InlineData("Paid Subscription from Introductory Offer", "Pay As You Go", "")]
    [InlineData("Upgrade From Introductory Offer", "Free Trial", "TrialConversion")]
    [InlineData("Renew", "", "Renewal")]
    [InlineData("Renewal from Billing Retry", "", "Renewal")]
    [InlineData("Upgrade from Grace Period", "", "Renewal")]
    [InlineData("Renewal Extension of Paid Subscription", "", "")]
    [InlineData("Billing Retry from Grace Period", "", "")]
    [InlineData("Cancel", "", "Cancellation")]
    [InlineData("Canceled from Billing Retry", "", "Cancellation")]
    [InlineData("Reactivate with Upgrade", "", "Reactivation")]
    [InlineData("Refund After Renewal Extension", "", "Refund")]
    [InlineData("Upgrade", "", "")]
    [InlineData("Something Apple adds later", "", "")]
    public void Classify_ShouldFollowApplesEventNames(string name, string offerType, string expected)
    {
        var kind = SubscriptionFigures.Classify(name, offerType);
        var counted = kind.GetType().GetProperties().Where(p => p.GetValue(kind) is true).Select(p => p.Name);

        string.Join(',', counted).Should().Be(expected);
    }

    [Fact]
    public void Figures_ShouldTakeTheLatestStatePerConnection_AndAddUpEvents()
    {
        var from = _day.AddDays(-6);
        List<RevenueSubscriptionDay> days =
        [
            Day(1, from.AddDays(-1), 80, paidOffers: 20),
            Day(2, from.AddDays(-1), 5),
            Day(1, _day.AddDays(-1), 500, monthly: 9999m),
            Day(1, _day, 90, monthly: 110m),
            Day(1, _day, 10, currency: "SAR", monthly: 50m),
            Day(3, _day.AddDays(-2), 7, currency: "EUR", monthly: 10m, connection: 2),
        ];
        List<RevenueSubscriptionEvent> events =
        [
            Event(1, "Start Introductory Offer", 10, "Free Trial", paid: false),
            Event(1, "Paid Subscription from Introductory Offer", 4, "Free Trial"),
            Event(1, "Cancel", 21),
            Event(1, "Cancel", 3, "Free Trial", paid: false),
        ];

        var (total, byApp) = SubscriptionFigures.Build(days, events, null, _rates, "USD", from, _day);

        total.ActiveSubscriptions.Should().Be(107, "a state is not added up over days");
        total.PreviousActiveSubscriptions.Should().Be(85);
        total.MrrProceeds.Should().Be(110m + 11m);
        total.MrrSales.Should().Be(242m);
        total.MrrSubscriptions.Should().Be(97, "SAR has no rate");
        total.TrialConversion.Should().Be(0.4);
        total.Churn.Should().Be(0.2, "21 of the 105 paying subscriptions; trials that end are apart");
        total.TrialCancellations.Should().Be(3);
        total.Products.Should().HaveCount(3);
        byApp.Keys.Should().BeEquivalentTo([1, 2, 3]);
        byApp[2].Should().BeEquivalentTo(new { Date = (DateOnly?)_day, ActiveSubscriptions = 0L, PreviousActiveSubscriptions = (long?)5, MrrProceeds = (decimal?)null }, o => o.ExcludingMissingMembers());
        byApp[1].Products.Should().BeEmpty();
        SubscriptionFigures.Build(days, events, 1, _rates, "USD", from, _day).Total.ActiveSubscriptions.Should().Be(100);
        SubscriptionFigures.Build([], [], null, _rates, "USD", from, _day).Total.Should().BeNull("an account without subscriptions shows nothing");
    }

    [Fact]
    public void SubscriptionFrom_ShouldRepeatAWeek_ButNeverMoreThanTheBackfill()
    {
        RevenueRules.SubscriptionFrom(_day, _day.AddDays(-2)).Should().Be(_day.AddDays(-9));
        RevenueRules.SubscriptionFrom(_day, _day.AddDays(-400)).Should().Be(_day.AddDays(-RevenueRules.AppleBackfillDays));
    }
}
