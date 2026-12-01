using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Models;
using Storeasy.Infrastructure.StoreClients;
using Storeasy.Infrastructure.StoreMetrics;
using System.Globalization;
using System.Text;

namespace Storeasy.Infrastructure.Revenue;

/// <summary>
/// <see cref="IRevenueGateway"/> over <see cref="StoreApiClient"/>: App Store Connect <c>GET /v1/salesReports</c> with the
/// connection's API key (developer.apple.com/documentation/appstoreconnectapi/get-v1-salesreports: frequency DAILY,
/// reportType SALES, reportSubType SUMMARY, version 1_0, a gzip answer), the Play reports bucket with the service account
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
    public async Task<string> ReadAppleSalesAsync(string secretJson, string vendorNumber, DateOnly day, CancellationToken cancellationToken)
    {
        var url = $"{StoreEventsGateway.AppleBase}/v1/salesReports?filter[frequency]=DAILY&filter[reportType]=SALES&filter[reportSubType]=SUMMARY"
                  + $"&filter[vendorNumber]={Uri.EscapeDataString(vendorNumber)}&filter[reportDate]={day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}&filter[version]=1_0";
        var bytes = await _client.BytesOrNotFoundAsync(url, _client.AppleToken(secretJson), StoreMetricsGateway.MaxFileBytes, cancellationToken, AppleReportAccept);

        return bytes == null ? null : StoreMetricsGateway.Inflate(bytes);
    }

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
}
