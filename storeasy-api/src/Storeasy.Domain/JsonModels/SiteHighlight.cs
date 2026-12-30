namespace Storeasy.Domain.JsonModels;

/// <summary>
/// One line of <see cref="SiteHighlights"/>.
/// </summary>
public class SiteHighlight
{
    /// <summary>
    /// Source, search or page address.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Visits of a source, clicks of a search or page.
    /// </summary>
    public long Count { get; set; }

    /// <summary>
    /// Times shown in Google Search results; null for a source.
    /// </summary>
    public long? Impressions { get; set; }

    /// <summary>
    /// Average position in Google Search results; null for a source.
    /// </summary>
    public double? Position { get; set; }
}
