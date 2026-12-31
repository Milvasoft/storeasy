using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Marketing;
using Storeasy.Application.Utils.Models;
using Storeasy.Domain.JsonModels;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Storeasy.Infrastructure.Marketing;

/// <summary>
/// <see cref="IOpenPanelApi"/> over HTTP (named client <see cref="HttpClientName"/>). The address is the organization's own
/// entry, so the client connects to public addresses only and follows no redirects.
/// </summary>
/// <param name="httpClientFactory"></param>
/// <param name="options"></param>
public sealed class OpenPanelClient(IHttpClientFactory httpClientFactory, MarketingOptions options) : IOpenPanelApi
{
    /// <summary>
    /// Name of the HTTP client.
    /// </summary>
    public const string HttpClientName = "openpanel";

    private const int _maxErrorLength = 300;

    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly MarketingOptions _options = options;

    /// <inheritdoc/>
    public Task<List<OpenPanelProject>> ListProjectsAsync(OpenPanelAccess access, CancellationToken cancellationToken)
        => GetAsync(access, "/manage/projects", OpenPanelResponses.Projects, cancellationToken);

    /// <inheritdoc/>
    public async Task<List<OpenPanelTrafficDay>> GetTrafficAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        // The end is an instant for OpenPanel: a date alone ends at its midnight, so the day after is asked and left out.
        var days = await GetAsync(access, $"{Insights(projectId)}/overview?{Period(from, to.AddDays(1))}&interval=day", OpenPanelResponses.Traffic, cancellationToken);

        return [.. days.Where(d => d.Date >= from && d.Date <= to)];
    }

    /// <inheritdoc/>
    public async Task<List<OpenPanelSearchDay>> GetSearchAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var days = await GetAsync(access, $"{Insights(projectId)}/gsc/overview?{Period(from, to)}&interval=day", OpenPanelResponses.Search, cancellationToken);

        return [.. days.Where(d => d.Date >= from && d.Date <= to)];
    }

    /// <inheritdoc/>
    public Task<List<SiteHighlight>> GetReferrersAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, int limit, CancellationToken cancellationToken)
        => GetAsync(access, $"{Insights(projectId)}/traffic/referrers?{Period(from, to.AddDays(1))}&breakdown=referrer_name", json => OpenPanelResponses.Referrers(json, limit), cancellationToken);

    /// <inheritdoc/>
    public Task<List<SiteHighlight>> GetSearchQueriesAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, int limit, CancellationToken cancellationToken)
        => GetAsync(access, $"{Insights(projectId)}/gsc/queries?{Period(from, to)}&limit={limit.ToString(CultureInfo.InvariantCulture)}", json => OpenPanelResponses.SearchRows(json, "query", limit), cancellationToken);

    /// <inheritdoc/>
    public Task<List<SiteHighlight>> GetSearchPagesAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, int limit, CancellationToken cancellationToken)
        => GetAsync(access, $"{Insights(projectId)}/gsc/pages?{Period(from, to)}&limit={limit.ToString(CultureInfo.InvariantCulture)}", json => OpenPanelResponses.SearchRows(json, "page", limit), cancellationToken);

    private static string Insights(string projectId) => $"/insights/{Uri.EscapeDataString(projectId)}";

    private static string Period(DateOnly from, DateOnly to) => string.Create(CultureInfo.InvariantCulture, $"startDate={from:yyyy-MM-dd}&endDate={to:yyyy-MM-dd}");

    private async Task<T> GetAsync<T>(OpenPanelAccess access, string path, Func<string, T> read, CancellationToken cancellationToken)
    {
        try
        {
            return await SendAsync(access, path, read, cancellationToken);
        }
        catch (StoreCallException ex) when (ex.StatusCode == 429)
        {
            await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(_options.BusyPauseSeconds, 0, 60)), cancellationToken);

            return await SendAsync(access, path, read, cancellationToken);
        }
    }

    private async Task<T> SendAsync<T>(OpenPanelAccess access, string path, Func<string, T> read, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{access.BaseUrl}{path}");

        request.Headers.TryAddWithoutValidation("openpanel-client-id", access.ClientId);
        request.Headers.TryAddWithoutValidation("openpanel-client-secret", access.ClientSecret);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.RequestTimeoutSeconds)));

        try
        {
            using var response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request, timeout.Token);
            var text = await response.Content.ReadAsStringAsync(timeout.Token);
            var status = (int)response.StatusCode;

            if (!response.IsSuccessStatusCode)
                throw new StoreCallException($"OpenPanel answered {status}: {(text.Length > _maxErrorLength ? text[.._maxErrorLength] : text)}", status, status == 429 || status >= 500);

            return read(text);
        }
        catch (JsonException)
        {
            throw new StoreCallException("The address did not answer like an OpenPanel API.", null, transient: false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new StoreCallException("OpenPanel did not answer in time.", null, transient: true);
        }
        catch (HttpRequestException ex)
        {
            throw new StoreCallException($"OpenPanel could not be reached: {ex.Message}", null, transient: true);
        }
    }
}
