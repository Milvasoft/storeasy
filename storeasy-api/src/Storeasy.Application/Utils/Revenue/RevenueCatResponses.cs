using System.Globalization;
using System.Text.Json;
using Storeasy.Domain.JsonModels;

namespace Storeasy.Application.Utils.Revenue;

/// <summary>
/// A RevenueCat project.
/// </summary>
/// <param name="Id">Project id.</param>
/// <param name="Name">Name.</param>
public sealed record RevenueCatProject(string Id, string Name);

/// <summary>
/// The overview metrics of a project.
/// </summary>
/// <param name="Currency">Currency of the amounts.</param>
/// <param name="Metrics">Metrics.</param>
public sealed record RevenueCatOverview(string Currency, List<RevenueCatMetric> Metrics);

/// <summary>
/// Reads RevenueCat API v2 answers (https://www.revenuecat.com/docs/api-v2): the project list (<c>GET /v2/projects</c>:
/// <c>items[]</c> with <c>id</c> and <c>name</c>), the overview metrics (<c>GET /v2/projects/{id}/metrics/overview</c>:
/// <c>currency</c> and <c>metrics[]</c> with <c>id</c>, <c>name</c>, <c>unit</c>, <c>period</c>, <c>value</c>) and a chart
/// (<c>GET /v2/projects/{id}/charts/revenue</c>: <c>measures[]</c> and <c>values[]</c> with <c>cohort</c> in Unix seconds,
/// <c>measure</c> as the index of a measure and <c>value</c>).
/// </summary>
public static class RevenueCatResponses
{
    /// <summary>
    /// Metric id of monthly recurring revenue.
    /// </summary>
    public const string Mrr = "mrr";

    /// <summary>
    /// Metric id of the revenue of the last 28 days.
    /// </summary>
    public const string Revenue = "revenue";

    /// <summary>
    /// Metric id of active paid subscriptions.
    /// </summary>
    public const string ActiveSubscriptions = "active_subscriptions";

    /// <summary>
    /// Metric id of active trials.
    /// </summary>
    public const string ActiveTrials = "active_trials";

    /// <summary>
    /// Metric id of new customers.
    /// </summary>
    public const string NewCustomers = "new_customers";

    /// <summary>
    /// The projects of a list answer.
    /// </summary>
    public static List<RevenueCatProject> Projects(string json)
    {
        using var document = JsonDocument.Parse(json);

        return [.. Items(document.RootElement, "items").Select(p => new RevenueCatProject(Text(p, "id"), Text(p, "name") ?? Text(p, "id"))).Where(p => p.Id != null)];
    }

    /// <summary>
    /// The next page address of a list answer, or null.
    /// </summary>
    public static string NextPage(string json)
    {
        using var document = JsonDocument.Parse(json);

        return Text(document.RootElement, "next_page");
    }

    /// <summary>
    /// The overview metrics.
    /// </summary>
    public static RevenueCatOverview Overview(string json)
    {
        using var document = JsonDocument.Parse(json);
        var metrics = Items(document.RootElement, "metrics").Select(m => new RevenueCatMetric
        {
            Id = Text(m, "id"),
            Name = Text(m, "name"),
            Unit = Text(m, "unit"),
            Period = Text(m, "period"),
            Value = m.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDecimal() : null,
        }).Where(m => m.Id != null).ToList();

        return new RevenueCatOverview(Text(document.RootElement, "currency"), metrics);
    }

    /// <summary>
    /// The value of a metric, or null.
    /// </summary>
    public static decimal? Value(IEnumerable<RevenueCatMetric> metrics, string id) => metrics.FirstOrDefault(m => m.Id == id)?.Value;

    /// <summary>
    /// The daily values of the revenue measure of a chart answer, by UTC day.
    /// </summary>
    public static Dictionary<DateOnly, decimal> DailyRevenue(string json)
    {
        using var document = JsonDocument.Parse(json);
        var measures = Items(document.RootElement, "measures").ToList();
        var measure = measures.FindIndex(m => (Text(m, "display_name") ?? string.Empty).Contains("Revenue", StringComparison.OrdinalIgnoreCase));
        var days = new Dictionary<DateOnly, decimal>();

        measure = measure < 0 ? 0 : measure;

        foreach (var entry in Items(document.RootElement, "values"))
        {
            var index = entry.TryGetProperty("measure", out var m) && m.ValueKind == JsonValueKind.Number ? m.GetInt32() : 0;

            if (index != measure || !entry.TryGetProperty("cohort", out var cohort) || cohort.ValueKind != JsonValueKind.Number || !entry.TryGetProperty("value", out var value) || value.ValueKind != JsonValueKind.Number)
                continue;

            var day = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(cohort.GetInt64()).UtcDateTime);

            days[day] = days.GetValueOrDefault(day) + value.GetDecimal();
        }

        return days;
    }

    /// <summary>
    /// A date as RevenueCat's chart queries take it.
    /// </summary>
    public static string Day(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static IEnumerable<JsonElement> Items(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array ? value.EnumerateArray() : [];

    private static string Text(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
