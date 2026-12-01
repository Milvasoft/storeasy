using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Models;
using Storeasy.Application.Utils.Revenue;
using System.Net.Http.Headers;

namespace Storeasy.Infrastructure.Revenue;

/// <summary>
/// <see cref="IRevenueCatApi"/> over RevenueCat API v2 (named HTTP client <see cref="HttpClientName"/>,
/// <c>Authorization: Bearer</c> with a secret v2 key; www.revenuecat.com/docs/api-v2). Charts and metrics are limited to
/// 25 requests a minute per key; the sync reads two per linked app.
/// </summary>
/// <param name="httpClientFactory"></param>
/// <param name="options"></param>
public sealed class RevenueCatClient(IHttpClientFactory httpClientFactory, RevenueOptions options) : IRevenueCatApi
{
    /// <summary>
    /// Name of the HTTP client.
    /// </summary>
    public const string HttpClientName = "revenuecat";

    private const int _maxPages = 10;
    private const int _maxErrorLength = 300;

    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly RevenueOptions _options = options;

    /// <inheritdoc/>
    public async Task<List<RevenueCatProject>> ListProjectsAsync(string key, CancellationToken cancellationToken)
    {
        var projects = new List<RevenueCatProject>();
        var next = "/projects?limit=100";

        for (var page = 0; next != null && page < _maxPages; page++)
        {
            var json = await GetAsync(key, next, cancellationToken);

            projects.AddRange(RevenueCatResponses.Projects(json));
            next = RevenueCatResponses.NextPage(json);

            if (next != null && next.StartsWith(_options.RevenueCatBaseUrl, StringComparison.OrdinalIgnoreCase))
                next = next[_options.RevenueCatBaseUrl.TrimEnd('/').Length..];
            else if (next != null && next.StartsWith("/v2/", StringComparison.Ordinal))
                next = next[3..];
        }

        return projects;
    }

    /// <inheritdoc/>
    public async Task<RevenueCatOverview> GetOverviewAsync(string key, string projectId, string currency, CancellationToken cancellationToken)
        => RevenueCatResponses.Overview(await GetAsync(key, $"/projects/{Uri.EscapeDataString(projectId)}/metrics/overview?currency={Uri.EscapeDataString(currency)}", cancellationToken));

    /// <inheritdoc/>
    public async Task<Dictionary<DateOnly, decimal>> GetDailyRevenueAsync(string key, string projectId, string currency, DateOnly from, DateOnly to, CancellationToken cancellationToken)
        => RevenueCatResponses.DailyRevenue(await GetAsync(key,
                                                           $"/projects/{Uri.EscapeDataString(projectId)}/charts/revenue?start_date={RevenueCatResponses.Day(from)}&end_date={RevenueCatResponses.Day(to)}&resolution=0&currency={Uri.EscapeDataString(currency)}",
                                                           cancellationToken));

    private async Task<string> GetAsync(string key, string path, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{_options.RevenueCatBaseUrl.TrimEnd('/')}{path}");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.RequestTimeoutSeconds)));

        try
        {
            using var response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request, timeout.Token);
            var text = await response.Content.ReadAsStringAsync(timeout.Token);
            var status = (int)response.StatusCode;

            if (!response.IsSuccessStatusCode)
                throw new StoreCallException($"RevenueCat answered {status}: {(text.Length > _maxErrorLength ? text[.._maxErrorLength] : text)}", status, status == 429 || status >= 500);

            return text;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new StoreCallException("RevenueCat did not answer in time.", null, transient: true);
        }
        catch (HttpRequestException ex)
        {
            throw new StoreCallException($"RevenueCat could not be reached: {ex.Message}", null, transient: true);
        }
    }
}
