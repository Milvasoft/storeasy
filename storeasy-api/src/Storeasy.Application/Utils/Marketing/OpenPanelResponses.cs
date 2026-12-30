using Storeasy.Domain.JsonModels;
using System.Globalization;
using System.Text.Json;

namespace Storeasy.Application.Utils.Marketing;

/// <summary>
/// How an OpenPanel is reached.
/// </summary>
/// <param name="BaseUrl">Address of its API, without a slash at the end.</param>
/// <param name="ClientId">Client id.</param>
/// <param name="ClientSecret">Client secret.</param>
public sealed record OpenPanelAccess(string BaseUrl, string ClientId, string ClientSecret);

/// <summary>
/// An OpenPanel project.
/// </summary>
/// <param name="Id">Project id.</param>
/// <param name="Name">Name.</param>
/// <param name="OrganizationId">OpenPanel organization that owns it.</param>
/// <param name="Domain">Address of its site, when set.</param>
public sealed record OpenPanelProject(string Id, string Name, string OrganizationId, string Domain);

/// <summary>
/// The visits of a project on one day.
/// </summary>
/// <param name="Date">Day.</param>
/// <param name="Visits">Sessions.</param>
/// <param name="PageViews">Screen views.</param>
/// <param name="BounceRate">Share of the visits that bounced (0 to 1).</param>
/// <param name="VisitSeconds">Average session length in seconds.</param>
public sealed record OpenPanelTrafficDay(DateOnly Date, long Visits, long PageViews, double BounceRate, double VisitSeconds);

/// <summary>
/// The Google Search results of a project on one day.
/// </summary>
/// <param name="Date">Day.</param>
/// <param name="Clicks">Clicks.</param>
/// <param name="Impressions">Impressions.</param>
/// <param name="Position">Average position.</param>
public sealed record OpenPanelSearchDay(DateOnly Date, long Clicks, long Impressions, double Position);

/// <summary>
/// Reads OpenPanel API answers. Numbers may arrive as JSON strings (ClickHouse writes 64 bit integers that way), so both
/// forms are read. An answer without the expected list throws a <see cref="JsonException"/>: the address is not an
/// OpenPanel API.
/// </summary>
public static class OpenPanelResponses
{
    /// <summary>
    /// The projects of <c>GET /manage/projects</c> (<c>data[]</c>), by name.
    /// </summary>
    public static List<OpenPanelProject> Projects(string json)
    {
        using var document = JsonDocument.Parse(json);

        return [.. List(document.RootElement, "data").Select(p => new OpenPanelProject(Text(p, "id"), Text(p, "name") ?? Text(p, "id"), Text(p, "organizationId"), Text(p, "domain")))
                                                     .Where(p => !string.IsNullOrEmpty(p.Id))
                                                     .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>
    /// The days of <c>GET /insights/{projectId}/overview</c> (<c>series[]</c>).
    /// </summary>
    public static List<OpenPanelTrafficDay> Traffic(string json)
    {
        using var document = JsonDocument.Parse(json);

        return [.. List(document.RootElement, "series").Select(d => (Day: Day(d), Row: d))
                                                       .Where(d => d.Day.HasValue)
                                                       .Select(d => new OpenPanelTrafficDay(d.Day.Value, Count(d.Row, "total_sessions"), Count(d.Row, "total_screen_views"), Math.Clamp(Number(d.Row, "bounce_rate") / 100, 0, 1), Number(d.Row, "avg_session_duration")))
                                                       .DistinctBy(d => d.Date)];
    }

    /// <summary>
    /// The days of <c>GET /insights/{projectId}/gsc/overview</c> (<c>data[]</c>).
    /// </summary>
    public static List<OpenPanelSearchDay> Search(string json)
    {
        using var document = JsonDocument.Parse(json);

        return [.. List(document.RootElement, "data").Select(d => (Day: Day(d), Row: d))
                                                     .Where(d => d.Day.HasValue)
                                                     .Select(d => new OpenPanelSearchDay(d.Day.Value, Count(d.Row, "clicks"), Count(d.Row, "impressions"), Number(d.Row, "position")))
                                                     .DistinctBy(d => d.Date)];
    }

    /// <summary>
    /// The rows of <c>GET /insights/{projectId}/traffic/referrers</c>, most visits first; a source without a name is a direct
    /// visit.
    /// </summary>
    public static List<SiteHighlight> Referrers(string json, int limit)
    {
        using var document = JsonDocument.Parse(json);

        return [.. List(document.RootElement, null).Select(r => new SiteHighlight { Name = Text(r, "name") is { Length: > 0 } name ? name : null, Count = Count(r, "sessions") })
                                                   .Where(r => r.Count > 0)
                                                   .OrderByDescending(r => r.Count)
                                                   .Take(limit)];
    }

    /// <summary>
    /// The rows of <c>GET /insights/{projectId}/gsc/queries</c> or <c>/gsc/pages</c>, most clicks first; <paramref name="name"/>
    /// is the property that names a row (<c>query</c>, <c>page</c>).
    /// </summary>
    public static List<SiteHighlight> SearchRows(string json, string name, int limit)
    {
        using var document = JsonDocument.Parse(json);

        return [.. List(document.RootElement, null).Select(r => new SiteHighlight
                                                   {
                                                       Name = Text(r, name),
                                                       Count = Count(r, "clicks"),
                                                       Impressions = Count(r, "impressions"),
                                                       Position = Math.Round(Number(r, "position"), 1),
                                                   })
                                                   .Where(r => !string.IsNullOrEmpty(r.Name))
                                                   .OrderByDescending(r => r.Count)
                                                   .ThenByDescending(r => r.Impressions)
                                                   .Take(limit)];
    }

    /// <summary>
    /// The list <paramref name="name"/> of an answer, or the answer itself without a name.
    /// </summary>
    private static JsonElement.ArrayEnumerator List(JsonElement root, string name)
    {
        var list = name == null ? root : root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var value) ? value : default;

        return list.ValueKind == JsonValueKind.Array ? list.EnumerateArray() : throw new JsonException($"The answer has no {name ?? "list"}.");
    }

    /// <summary>
    /// The day of a row: a date, or the instant its day starts. OpenPanel cuts days in the project's time zone and may write
    /// that midnight in UTC, so the instant is taken to the nearest midnight.
    /// </summary>
    private static DateOnly? Day(JsonElement row)
    {
        if (Text(row, "date") is not string text)
            return null;

        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            return day;

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var instant) ? DateOnly.FromDateTime(instant.AddHours(12)) : null;
    }

    private static long Count(JsonElement row, string name) => (long)Math.Clamp(Math.Round(Number(row, name)), 0, 1e15);

    private static double Number(JsonElement row, string name)
    {
        if (row.ValueKind != JsonValueKind.Object || !row.TryGetProperty(name, out var value))
            return 0;

        var number = value.ValueKind switch
        {
            JsonValueKind.Number => value.GetDouble(),
            JsonValueKind.String when double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => 0,
        };

        return double.IsFinite(number) ? number : 0;
    }

    private static string Text(JsonElement row, string name)
        => row.ValueKind == JsonValueKind.Object && row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
