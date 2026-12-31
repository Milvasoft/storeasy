using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Models;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Infrastructure.StoreClients;
using Storeasy.Infrastructure.StoreMetrics;
using System.Globalization;
using System.Text;

namespace Storeasy.Infrastructure.Revenue;

/// <summary>
/// <see cref="IRevenueGateway"/> over <see cref="StoreApiClient"/>: App Store Connect <c>GET /v1/salesReports</c> with the
/// connection's API key (developer.apple.com/documentation/appstoreconnectapi/get-v1-salesreports: frequency DAILY, and
/// YEARLY and MONTHLY for the download history,
/// reportType SALES with version 1_0, SUBSCRIPTION and SUBSCRIPTION_EVENT with version 1_3, reportSubType SUMMARY, a gzip
/// answer), the Play reports bucket with the service account
/// (read only storage scope) and the ECB reference rates (no credential).
/// </summary>
/// <param name="client"></param>
/// <param name="options"></param>
public sealed class RevenueGateway(StoreApiClient client, RevenueOptions options) : IRevenueGateway
{
    private readonly StoreApiClient _client = client;
    private readonly RevenueOptions _options = options;

    /// <summary>
    /// Accept header App Store Connect requires for sales and finance report downloads.
    /// </summary>
    public const string AppleReportAccept = "application/a-gzip";

    /// <inheritdoc/>
    public Task<string> ReadAppleSalesAsync(string secretJson, string vendorNumber, DateOnly day, CancellationToken cancellationToken)
        => ReadAppleAsync(secretJson, vendorNumber, "SALES", "1_0", day, cancellationToken);

    /// <inheritdoc/>
    public async Task<string> ReadAppleSalesPeriodAsync(string secretJson, string vendorNumber, int year, int? month, CancellationToken cancellationToken)
    {
        try
        {
            return month is int m
                ? await ReadAppleAsync(secretJson, vendorNumber, "SALES", "1_0", "MONTHLY", string.Create(CultureInfo.InvariantCulture, $"{year:0000}-{m:00}"), cancellationToken)
                : await ReadAppleAsync(secretJson, vendorNumber, "SALES", "1_0", "YEARLY", year.ToString("0000", CultureInfo.InvariantCulture), cancellationToken);
        }
        catch (StoreCallException ex) when (ex.StatusCode == 410)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public Task<string> ReadAppleSubscriptionsAsync(string secretJson, string vendorNumber, DateOnly day, CancellationToken cancellationToken)
        => ReadAppleAsync(secretJson, vendorNumber, "SUBSCRIPTION", SubscriptionReports.Version, day, cancellationToken);

    /// <inheritdoc/>
    public Task<string> ReadAppleSubscriptionEventsAsync(string secretJson, string vendorNumber, DateOnly day, CancellationToken cancellationToken)
        => ReadAppleAsync(secretJson, vendorNumber, "SUBSCRIPTION_EVENT", SubscriptionReports.Version, day, cancellationToken);

    /// <inheritdoc/>
    public async Task<byte[]> ReadPlayFileAsync(string secretJson, string bucket, string objectName, CancellationToken cancellationToken)
    {
        var token = await _client.GoogleTokenAsync(secretJson, cancellationToken, StoreMetricsGateway.StorageScope);

        return await _client.BytesOrNotFoundAsync($"{StoreMetricsGateway.StorageBaseUrl}/b/{Uri.EscapeDataString(bucket)}/o/{Uri.EscapeDataString(objectName)}?alt=media",
                                                  token,
                                                  StoreMetricsGateway.MaxFileBytes,
                                                  cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<string> ReadEuroRatesAsync(CancellationToken cancellationToken)
    {
        var bytes = await _client.BytesOrNotFoundAsync(_options.EuroRatesUrl, null, StoreMetricsGateway.MaxFileBytes, cancellationToken);

        return bytes == null ? null : Encoding.UTF8.GetString(bytes);
    }

    private Task<string> ReadAppleAsync(string secretJson, string vendorNumber, string reportType, string version, DateOnly day, CancellationToken cancellationToken)
        => ReadAppleAsync(secretJson, vendorNumber, reportType, version, "DAILY", day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), cancellationToken);

    private async Task<string> ReadAppleAsync(string secretJson, string vendorNumber, string reportType, string version, string frequency, string reportDate, CancellationToken cancellationToken)
    {
        var url = $"{StoreEventsGateway.AppleBase}/v1/salesReports?filter[frequency]={frequency}&filter[reportType]={reportType}&filter[reportSubType]=SUMMARY"
                  + $"&filter[vendorNumber]={Uri.EscapeDataString(vendorNumber)}&filter[reportDate]={reportDate}&filter[version]={version}";
        var bytes = await _client.BytesOrNotFoundAsync(url, _client.AppleToken(secretJson), StoreMetricsGateway.MaxFileBytes, cancellationToken, AppleReportAccept);

        return bytes == null ? null : StoreMetricsGateway.Inflate(bytes);
    }
}
