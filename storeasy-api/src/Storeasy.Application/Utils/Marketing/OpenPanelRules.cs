namespace Storeasy.Application.Utils.Marketing;

/// <summary>
/// Rules of the OpenPanel connection and the marketing sites: addresses and how far back a read goes.
/// </summary>
public static class OpenPanelRules
{
    /// <summary>
    /// Days before the last read that are read again: Google Search data arrives two or three days late and is corrected.
    /// </summary>
    public const int RefreshDays = 7;

    /// <summary>
    /// Days the sources, searches and pages of a site cover.
    /// </summary>
    public const int HighlightDays = 28;

    /// <summary>
    /// Rows kept per list of sources, searches and pages.
    /// </summary>
    public const int HighlightRows = 10;

    private const string _cloudApiHost = "api.openpanel.dev";
    private const string _cloudDashboard = "https://dashboard.openpanel.dev";
    private const string _selfHostedApiPath = "/api";

    /// <summary>
    /// The API address as stored (absolute, no query, no slash at the end), or null when it is not one.
    /// </summary>
    public static string NormalizeBaseUrl(string value)
        => Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) && uri.UserInfo.Length == 0
            ? uri.GetLeftPart(UriPartial.Path).TrimEnd('/')
            : null;

    /// <summary>
    /// The address of a site as stored: absolute http(s), <c>https://</c> added when left out. An empty string clears it, null
    /// means it is not an address.
    /// </summary>
    public static string NormalizeSiteUrl(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var text = value.Trim();

        if (!text.Contains("://", StringComparison.Ordinal))
            text = $"https://{text}";

        return Uri.TryCreate(text, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) && uri.UserInfo.Length == 0 && uri.Host.Contains('.')
            ? uri.AbsoluteUri.TrimEnd('/')
            : null;
    }

    /// <summary>
    /// The page of a project in OpenPanel's own dashboard: next to the API of a self hosted OpenPanel, or the cloud's. Null when
    /// the API address does not tell.
    /// </summary>
    public static string DashboardUrl(string baseUrl, string organizationId, string projectId)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(organizationId) || string.IsNullOrEmpty(projectId))
            return null;

        var root = string.Equals(uri.Host, _cloudApiHost, StringComparison.OrdinalIgnoreCase)
            ? _cloudDashboard
            : baseUrl.EndsWith(_selfHostedApiPath, StringComparison.OrdinalIgnoreCase) ? baseUrl[..^_selfHostedApiPath.Length] : null;

        return root == null ? null : $"{root}/{Uri.EscapeDataString(organizationId)}/{Uri.EscapeDataString(projectId)}";
    }

    /// <summary>
    /// First day to read: the whole backfill without an earlier read, otherwise a week before the last day read.
    /// </summary>
    public static DateOnly ReadFrom(DateOnly today, DateOnly? lastRead, int backfillDays)
    {
        var first = today.AddDays(-Math.Max(RefreshDays, backfillDays));
        var from = lastRead?.AddDays(-RefreshDays) ?? first;

        return from < first ? first : from;
    }

    /// <summary>
    /// The UTC day of an instant.
    /// </summary>
    public static DateOnly? DayOf(DateTime? instant) => instant is DateTime value ? DateOnly.FromDateTime(value) : null;
}
