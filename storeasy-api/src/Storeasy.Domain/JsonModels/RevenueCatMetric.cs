namespace Storeasy.Domain.JsonModels;

/// <summary>
/// One overview metric of RevenueCat (<c>GET /v2/projects/{project_id}/metrics/overview</c>).
/// </summary>
public class RevenueCatMetric
{
    /// <summary>
    /// Metric id (for example <c>mrr</c>, <c>active_trials</c>).
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    /// Name as RevenueCat shows it.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Unit (<c>$</c>, <c>#</c>...).
    /// </summary>
    public string Unit { get; set; }

    /// <summary>
    /// Period (<c>P0D</c> now, <c>P28D</c> the last 28 days).
    /// </summary>
    public string Period { get; set; }

    /// <summary>
    /// Value.
    /// </summary>
    public decimal? Value { get; set; }
}
