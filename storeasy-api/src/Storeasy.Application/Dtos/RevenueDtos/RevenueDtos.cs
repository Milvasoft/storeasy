namespace Storeasy.Application.Dtos.RevenueDtos;

/// <summary>
/// What a revenue read did.
/// </summary>
/// <param name="Sources">Sources read.</param>
/// <param name="Rows">Rows written.</param>
/// <param name="Failed">Sources that could not be read, with the reason.</param>
public sealed record RevenueSyncSummary(int Sources, int Rows, List<string> Failed);

/// <summary>
/// A revenue report request.
/// </summary>
public sealed record RevenueFilter
{
    /// <summary>Organization.</summary>
    public int OrganizationId { get; init; }

    /// <summary>One app.</summary>
    public int? AppId { get; init; }

    /// <summary>One store.</summary>
    public StoreKind? Store { get; init; }

    /// <summary>One country (ISO 3166 alpha-2).</summary>
    public string Country { get; init; }

    /// <summary>One product type.</summary>
    public RevenueProductType? ProductType { get; init; }

    /// <summary>First day.</summary>
    public DateOnly? From { get; init; }

    /// <summary>Last day.</summary>
    public DateOnly? To { get; init; }

    /// <summary>Last days ending yesterday, when no dates are given (default 30).</summary>
    public int? Days { get; init; }
}

/// <summary>
/// A store connection's sales report reading.
/// </summary>
public class RevenueFeedDto
{
    /// <summary>Connection.</summary>
    public int ConnectionId { get; set; }

    /// <summary>Connection name.</summary>
    public string ConnectionName { get; set; }

    /// <summary>Store.</summary>
    public StoreKind Store { get; set; }

    /// <summary>State.</summary>
    public MetricFeedStatus Status { get; set; }

    /// <summary>App Store vendor number.</summary>
    public string VendorNumber { get; set; }

    /// <summary>Play reports bucket.</summary>
    public string ReportBucket { get; set; }

    /// <summary>Last read.</summary>
    public DateTime? LastSucceededDate { get; set; }

    /// <summary>Latest sales day read.</summary>
    public DateOnly? LatestDataDate { get; set; }

    /// <summary>Why the last read failed or what it needs.</summary>
    public string LastError { get; set; }

    /// <summary>Latest day of the App Store subscription reports; null without subscriptions.</summary>
    public DateOnly? SubscriptionLatestDate { get; set; }

    /// <summary>Why the last read of the subscription reports failed.</summary>
    public string SubscriptionError { get; set; }

    /// <summary>Whether the store offers a sales API storeasy reads (false for the Microsoft Store and other channels).</summary>
    public bool Supported { get; set; }
}

/// <summary>
/// A RevenueCat key of the organization: never the key.
/// </summary>
public class RevenueCatConnectionDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Name.</summary>
    public string Name { get; set; }

    /// <summary>The end of the key and the projects it reaches.</summary>
    public string Fingerprint { get; set; }

    /// <summary>Result of the last check.</summary>
    public ConnectionStatus Status { get; set; }

    /// <summary>When RevenueCat last accepted the key.</summary>
    public DateTime? LastVerifiedDate { get; set; }

    /// <summary>Why the last check or read failed.</summary>
    public string LastVerifyError { get; set; }
}

/// <summary>
/// A RevenueCat project and the app linked to it.
/// </summary>
public class RevenueCatProjectDto
{
    /// <summary>Project id.</summary>
    public string Id { get; set; }

    /// <summary>Name.</summary>
    public string Name { get; set; }

    /// <summary>App linked to it.</summary>
    public int? AppId { get; set; }

    /// <summary>RevenueCat connection whose key reaches it.</summary>
    public int ConnectionId { get; set; }

    /// <summary>Name of that connection.</summary>
    public string ConnectionName { get; set; }

    /// <summary>When its metrics were last read.</summary>
    public DateTime? SyncedDate { get; set; }

    /// <summary>Why the last read failed.</summary>
    public string SyncError { get; set; }
}

/// <summary>
/// The organization's revenue sources.
/// </summary>
public class RevenueSourcesDto
{
    /// <summary>Reporting currency.</summary>
    public string ReportingCurrency { get; set; }

    /// <summary>Currencies that can be chosen.</summary>
    public List<string> ReportingCurrencies { get; set; } = [];

    /// <summary>Store connections.</summary>
    public List<RevenueFeedDto> Feeds { get; set; } = [];

    /// <summary>First RevenueCat key, or null (all of them are in <see cref="RevenueCatConnections"/>).</summary>
    public RevenueCatConnectionDto RevenueCat { get; set; }

    /// <summary>RevenueCat keys, by name.</summary>
    public List<RevenueCatConnectionDto> RevenueCatConnections { get; set; } = [];

    /// <summary>RevenueCat project links of the apps.</summary>
    public List<RevenueCatProjectDto> RevenueCatLinks { get; set; } = [];

    /// <summary>Latest ECB rate day stored.</summary>
    public DateOnly? RatesDate { get; set; }
}

/// <summary>
/// A labelled amount.
/// </summary>
public class RevenueSliceDto
{
    /// <summary>Key (a country code, a product type name, an app id).</summary>
    public string Key { get; set; }

    /// <summary>Label (an app name).</summary>
    public string Label { get; set; }

    /// <summary>Proceeds in the reporting currency.</summary>
    public decimal Proceeds { get; set; }

    /// <summary>What the customers paid, in the reporting currency.</summary>
    public decimal Sales { get; set; }

    /// <summary>Units.</summary>
    public long Units { get; set; }
}

/// <summary>
/// One day of revenue.
/// </summary>
public class RevenueDayDto
{
    /// <summary>Day.</summary>
    public DateOnly Date { get; set; }

    /// <summary>Proceeds in the reporting currency.</summary>
    public decimal Proceeds { get; set; }

    /// <summary>Sales in the reporting currency.</summary>
    public decimal Sales { get; set; }

    /// <summary>Units.</summary>
    public long Units { get; set; }

    /// <summary>Proceeds per app id.</summary>
    public Dictionary<int, decimal> ByApp { get; set; } = [];
}

/// <summary>
/// RevenueCat figures of an app or the organization (in the reporting currency).
/// </summary>
public class RevenueCatFiguresDto
{
    /// <summary>Day the overview was read.</summary>
    public DateOnly? Date { get; set; }

    /// <summary>Monthly recurring revenue.</summary>
    public decimal? Mrr { get; set; }

    /// <summary>Revenue of the last 28 days.</summary>
    public decimal? Revenue28Days { get; set; }

    /// <summary>Revenue of the period from the revenue chart.</summary>
    public decimal? PeriodRevenue { get; set; }

    /// <summary>Active paid subscriptions.</summary>
    public long? ActiveSubscriptions { get; set; }

    /// <summary>Active trials.</summary>
    public long? ActiveTrials { get; set; }

    /// <summary>New customers of the last 28 days.</summary>
    public long? NewCustomers { get; set; }
}

/// <summary>
/// One subscription product of the App Store on the figures' day.
/// </summary>
public class SubscriptionProductDto
{
    /// <summary>Apple Identifier of the subscription.</summary>
    public string Id { get; set; }

    /// <summary>Name.</summary>
    public string Name { get; set; }

    /// <summary>App, when it is linked.</summary>
    public int? AppId { get; set; }

    /// <summary>Standard duration as Apple writes it ("1 Month").</summary>
    public string Duration { get; set; }

    /// <summary>Paid subscriptions at the standard price.</summary>
    public long ActiveSubscriptions { get; set; }

    /// <summary>Free trials.</summary>
    public long ActiveTrials { get; set; }

    /// <summary>Paid offers.</summary>
    public long PaidOffers { get; set; }

    /// <summary>In billing retry.</summary>
    public long BillingRetry { get; set; }

    /// <summary>In the billing grace period.</summary>
    public long GracePeriod { get; set; }

    /// <summary>Estimated monthly proceeds.</summary>
    public decimal? MrrProceeds { get; set; }

    /// <summary>Estimated monthly customer price.</summary>
    public decimal? MrrSales { get; set; }
}

/// <summary>
/// How often a subscription event happened in the period.
/// </summary>
public class SubscriptionEventDto
{
    /// <summary>Event as Apple names it.</summary>
    public string Name { get; set; }

    /// <summary>Number of events.</summary>
    public long Quantity { get; set; }
}

/// <summary>
/// App Store subscription figures of an app or the organization, from Apple's Subscription and Subscription Event reports.
/// They describe the same purchases as the sales report and RevenueCat, so they are never added to either.
/// </summary>
public class SubscriptionFiguresDto
{
    /// <summary>Report day of the counts; null when the last week has no report.</summary>
    public DateOnly? Date { get; set; }

    /// <summary>Paid subscriptions at the standard price.</summary>
    public long ActiveSubscriptions { get; set; }

    /// <summary>The same count right before the period; null without a report.</summary>
    public long? PreviousActiveSubscriptions { get; set; }

    /// <summary>Free trials of every offer kind.</summary>
    public long ActiveTrials { get; set; }

    /// <summary>Paid offers (pay up front, pay as you go) of every offer kind.</summary>
    public long PaidOffers { get; set; }

    /// <summary>Free marketing opt-in bonus periods.</summary>
    public long MarketingOptIns { get; set; }

    /// <summary>In billing retry.</summary>
    public long BillingRetry { get; set; }

    /// <summary>In the billing grace period.</summary>
    public long GracePeriod { get; set; }

    /// <summary>Estimated monthly recurring proceeds (after Apple's commission) of the standard price subscriptions, in the reporting currency.</summary>
    public decimal? MrrProceeds { get; set; }

    /// <summary>The same at the price customers pay.</summary>
    public decimal? MrrSales { get; set; }

    /// <summary>Subscriptions the monthly amounts cover: less than the active ones when a duration or an exchange rate is missing.</summary>
    public long MrrSubscriptions { get; set; }

    /// <summary>New subscriptions without an offer in the period.</summary>
    public long NewSubscriptions { get; set; }

    /// <summary>Free trials started in the period.</summary>
    public long TrialStarts { get; set; }

    /// <summary>New subscriptions with a paid offer or an opt-in bonus in the period.</summary>
    public long OfferStarts { get; set; }

    /// <summary>Free trials that became paid at the standard price in the period.</summary>
    public long TrialConversions { get; set; }

    /// <summary>Trial conversions divided by trial starts of the same period (not the same people).</summary>
    public double? TrialConversion { get; set; }

    /// <summary>Renewals, also recovered ones.</summary>
    public long Renewals { get; set; }

    /// <summary>Subscriptions with a paid period that ended.</summary>
    public long Cancellations { get; set; }

    /// <summary>Subscriptions that ended without a paid period (trials, bonus periods).</summary>
    public long TrialCancellations { get; set; }

    /// <summary>Former subscribers who came back.</summary>
    public long Reactivations { get; set; }

    /// <summary>Refunds.</summary>
    public long Refunds { get; set; }

    /// <summary>Cancellations divided by the paying subscriptions right before the period.</summary>
    public double? Churn { get; set; }

    /// <summary>Every event of the period by Apple's name (only on the total).</summary>
    public List<SubscriptionEventDto> Events { get; set; } = [];

    /// <summary>Subscription products (only on the total).</summary>
    public List<SubscriptionProductDto> Products { get; set; } = [];
}

/// <summary>
/// The revenue report of a period.
/// </summary>
public class RevenueReportDto
{
    /// <summary>First day.</summary>
    public DateOnly From { get; set; }

    /// <summary>Last day.</summary>
    public DateOnly To { get; set; }

    /// <summary>Reporting currency.</summary>
    public string Currency { get; set; }

    /// <summary>Proceeds from the store reports.</summary>
    public decimal Proceeds { get; set; }

    /// <summary>Proceeds of the previous period.</summary>
    public decimal PreviousProceeds { get; set; }

    /// <summary>Change of the proceeds.</summary>
    public double? ProceedsChange { get; set; }

    /// <summary>What the customers paid.</summary>
    public decimal Sales { get; set; }

    /// <summary>Units.</summary>
    public long Units { get; set; }

    /// <summary>Whether some proceeds are estimated (Play sales before the month's earnings report).</summary>
    public bool Estimated { get; set; }

    /// <summary>Currencies without a reference rate: their amounts are left out.</summary>
    public List<string> Unconverted { get; set; } = [];

    /// <summary>Days.</summary>
    public List<RevenueDayDto> Daily { get; set; } = [];

    /// <summary>By country, largest first.</summary>
    public List<RevenueSliceDto> ByCountry { get; set; } = [];

    /// <summary>By product type.</summary>
    public List<RevenueSliceDto> ByProductType { get; set; } = [];

    /// <summary>By app (sales not matched to an app are under key 0).</summary>
    public List<RevenueSliceDto> ByApp { get; set; } = [];

    /// <summary>By store.</summary>
    public List<RevenueSliceDto> ByStore { get; set; } = [];

    /// <summary>By app in the previous period.</summary>
    public List<RevenueSliceDto> PreviousByApp { get; set; } = [];

    /// <summary>Units of the previous period.</summary>
    public long PreviousUnits { get; set; }

    /// <summary>RevenueCat, shown apart from the store reports and never added to them.</summary>
    public RevenueCatFiguresDto RevenueCat { get; set; }

    /// <summary>RevenueCat figures per linked app.</summary>
    public Dictionary<int, RevenueCatFiguresDto> RevenueCatByApp { get; set; } = [];

    /// <summary>App Store subscription reports, apart from the proceeds and RevenueCat; null without subscriptions or with a filter they cannot answer (country, another store or product type).</summary>
    public SubscriptionFiguresDto Subscriptions { get; set; }

    /// <summary>App Store subscription figures per app.</summary>
    public Dictionary<int, SubscriptionFiguresDto> SubscriptionsByApp { get; set; } = [];
}

/// <summary>
/// A dashboard figure with its change against the previous period.
/// </summary>
public class DashboardFigureDto
{
    /// <summary>Value.</summary>
    public decimal? Value { get; set; }

    /// <summary>Value of the previous period.</summary>
    public decimal? Previous { get; set; }

    /// <summary>Change as a fraction.</summary>
    public double? Change { get; set; }
}

/// <summary>
/// A store version of an app on the dashboard.
/// </summary>
public class DashboardVersionDto
{
    /// <summary>Store.</summary>
    public StoreKind Store { get; set; }

    /// <summary>Version.</summary>
    public string Version { get; set; }

    /// <summary>State as the store names it.</summary>
    public string State { get; set; }

    /// <summary>When it changed.</summary>
    public DateTime ChangedDate { get; set; }
}

/// <summary>
/// One app on the dashboard.
/// </summary>
public class DashboardAppDto
{
    /// <summary>App.</summary>
    public int AppId { get; set; }

    /// <summary>Name.</summary>
    public string Name { get; set; }

    /// <summary>Icon.</summary>
    public string IconUrl { get; set; }

    /// <summary>Proceeds.</summary>
    public DashboardFigureDto Revenue { get; set; } = new();

    /// <summary>Downloads (store page metrics).</summary>
    public DashboardFigureDto Downloads { get; set; } = new();

    /// <summary>Average rating of the period's reviews.</summary>
    public double? AverageRating { get; set; }

    /// <summary>Reviews of the period.</summary>
    public int NewReviews { get; set; }

    /// <summary>Latest version state per store.</summary>
    public List<DashboardVersionDto> Versions { get; set; } = [];

    /// <summary>Open rejection cases.</summary>
    public int OpenRejections { get; set; }

    /// <summary>Last time a version reached the store.</summary>
    public DateTime? LastReleaseDate { get; set; }

    /// <summary>RevenueCat figures, when the app is linked.</summary>
    public RevenueCatFiguresDto RevenueCat { get; set; }

    /// <summary>App Store subscription figures, when the app has subscriptions.</summary>
    public SubscriptionFiguresDto Subscriptions { get; set; }
}

/// <summary>
/// One point of the dashboard chart.
/// </summary>
public class DashboardDayDto
{
    /// <summary>Day.</summary>
    public DateOnly Date { get; set; }

    /// <summary>Proceeds.</summary>
    public decimal Revenue { get; set; }

    /// <summary>Downloads.</summary>
    public long Downloads { get; set; }

    /// <summary>Proceeds per app id.</summary>
    public Dictionary<int, decimal> RevenueByApp { get; set; } = [];

    /// <summary>Downloads per app id.</summary>
    public Dictionary<int, long> DownloadsByApp { get; set; } = [];
}

/// <summary>
/// Something that needs attention.
/// </summary>
public class AttentionItemDto
{
    /// <summary>Kind: rejection, plan, credential, compliance, job, package, eas.</summary>
    public string Kind { get; set; }

    /// <summary>Title.</summary>
    public string Title { get; set; }

    /// <summary>Detail.</summary>
    public string Detail { get; set; }

    /// <summary>App, when there is one.</summary>
    public int? AppId { get; set; }

    /// <summary>Where to act, a web route.</summary>
    public string Link { get; set; }

    /// <summary>When it happened or is due.</summary>
    public DateTime? Date { get; set; }

    /// <summary>danger or warning.</summary>
    public string Severity { get; set; }
}

/// <summary>
/// The organization dashboard.
/// </summary>
public class DashboardDto
{
    /// <summary>First day.</summary>
    public DateOnly From { get; set; }

    /// <summary>Last day.</summary>
    public DateOnly To { get; set; }

    /// <summary>First day of the previous period.</summary>
    public DateOnly PreviousFrom { get; set; }

    /// <summary>Last day of the previous period.</summary>
    public DateOnly PreviousTo { get; set; }

    /// <summary>Reporting currency.</summary>
    public string Currency { get; set; }

    /// <summary>Proceeds from the store reports.</summary>
    public DashboardFigureDto Revenue { get; set; } = new();

    /// <summary>Units sold (store reports).</summary>
    public DashboardFigureDto Units { get; set; } = new();

    /// <summary>Downloads (store page metrics).</summary>
    public DashboardFigureDto Downloads { get; set; } = new();

    /// <summary>Product page views.</summary>
    public DashboardFigureDto PageViews { get; set; } = new();

    /// <summary>Conversion (downloads per page view).</summary>
    public DashboardFigureDto Conversion { get; set; } = new();

    /// <summary>Average rating of the period's reviews.</summary>
    public DashboardFigureDto AverageRating { get; set; } = new();

    /// <summary>Reviews of the period.</summary>
    public DashboardFigureDto NewReviews { get; set; } = new();

    /// <summary>RevenueCat totals of the linked apps, shown apart from the store revenue.</summary>
    public RevenueCatFiguresDto RevenueCat { get; set; }

    /// <summary>App Store subscription reports, apart from the store revenue and RevenueCat; null without subscriptions.</summary>
    public SubscriptionFiguresDto Subscriptions { get; set; }

    /// <summary>Whether some proceeds are estimated.</summary>
    public bool RevenueEstimated { get; set; }

    /// <summary>Currencies without a reference rate.</summary>
    public List<string> Unconverted { get; set; } = [];

    /// <summary>Whether any store connection's sales reports are read.</summary>
    public bool HasRevenueSource { get; set; }

    /// <summary>Days.</summary>
    public List<DashboardDayDto> Daily { get; set; } = [];

    /// <summary>Apps.</summary>
    public List<DashboardAppDto> Apps { get; set; } = [];

    /// <summary>What needs attention, most urgent first.</summary>
    public List<AttentionItemDto> Attention { get; set; } = [];
}
