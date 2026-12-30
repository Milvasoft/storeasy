namespace Storeasy.Domain.JsonModels;

/// <summary>
/// The largest visit sources, Google searches and search landing pages of a marketing site over the days before its last
/// read.
/// </summary>
public class SiteHighlights
{
    /// <summary>
    /// First day covered.
    /// </summary>
    public DateOnly From { get; set; }

    /// <summary>
    /// Last day covered.
    /// </summary>
    public DateOnly To { get; set; }

    /// <summary>
    /// Sites and services the visits came from, most visits first; a null name is a direct visit.
    /// </summary>
    public List<SiteHighlight> Referrers { get; set; } = [];

    /// <summary>
    /// Google searches, most clicks first.
    /// </summary>
    public List<SiteHighlight> Queries { get; set; } = [];

    /// <summary>
    /// Pages opened from Google Search, most clicks first.
    /// </summary>
    public List<SiteHighlight> Pages { get; set; } = [];
}
