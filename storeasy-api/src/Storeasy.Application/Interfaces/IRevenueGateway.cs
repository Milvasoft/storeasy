namespace Storeasy.Application.Interfaces;

/// <summary>
/// Reads the raw sales reports with the store connections' existing credentials, and the ECB reference rates. Failures
/// throw <c>StoreCallException</c> (401 and 403: the key lacks the role or the bucket access).
/// </summary>
public interface IRevenueGateway
{
    /// <summary>
    /// App Store Connect <c>GET /v1/salesReports</c> (<c>SALES</c>, <c>SUMMARY</c>, <c>DAILY</c>, version <c>1_0</c>) of one
    /// day as text; null when Apple has no sales for the day (404).
    /// </summary>
    Task<string> ReadAppleSalesAsync(string secretJson, string vendorNumber, DateOnly day, CancellationToken cancellationToken);

    /// <summary>
    /// The same report over a whole year (<c>YEARLY</c>) or month (<c>MONTHLY</c>) as text; null when Apple has none (404)
    /// or no longer has it (410). Apple keeps yearly reports for good and monthly ones for a year.
    /// </summary>
    /// <param name="secretJson"></param>
    /// <param name="vendorNumber"></param>
    /// <param name="year"></param>
    /// <param name="month">Month, or null for the whole year.</param>
    /// <param name="cancellationToken"></param>
    Task<string> ReadAppleSalesPeriodAsync(string secretJson, string vendorNumber, int year, int? month, CancellationToken cancellationToken);

    /// <summary>
    /// App Store Connect <c>GET /v1/salesReports</c> (<c>SUBSCRIPTION</c>, <c>SUMMARY</c>, <c>DAILY</c>, version <c>1_3</c>) of
    /// one day as text; null when Apple has none for the day (404: no subscriptions, or not ready yet).
    /// </summary>
    Task<string> ReadAppleSubscriptionsAsync(string secretJson, string vendorNumber, DateOnly day, CancellationToken cancellationToken);

    /// <summary>
    /// App Store Connect <c>GET /v1/salesReports</c> (<c>SUBSCRIPTION_EVENT</c>, <c>SUMMARY</c>, <c>DAILY</c>, version
    /// <c>1_3</c>) of one day as text; null when Apple has none for the day (404).
    /// </summary>
    Task<string> ReadAppleSubscriptionEventsAsync(string secretJson, string vendorNumber, DateOnly day, CancellationToken cancellationToken);

    /// <summary>
    /// A file of the Play reports bucket (<c>sales/salesreport_YYYYMM.zip</c>, <c>earnings/earnings_YYYYMM.zip</c>); null when
    /// it does not exist.
    /// </summary>
    Task<byte[]> ReadPlayFileAsync(string secretJson, string bucket, string objectName, CancellationToken cancellationToken);

    /// <summary>
    /// The ECB reference rates of the last 90 days (XML).
    /// </summary>
    Task<string> ReadEuroRatesAsync(CancellationToken cancellationToken);
}
