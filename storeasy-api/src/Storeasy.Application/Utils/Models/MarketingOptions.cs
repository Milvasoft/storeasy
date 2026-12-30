namespace Storeasy.Application.Utils.Models;

/// <summary>
/// Settings of the marketing screen (<c>Storeasy:Marketing</c>).
/// </summary>
public class MarketingOptions
{
    /// <summary>
    /// Configuration section.
    /// </summary>
    public const string SectionName = "Storeasy:Marketing";

    /// <summary>
    /// Days of visits and Google searches read from OpenPanel the first time; later reads repeat the last week.
    /// </summary>
    public int BackfillDays { get; set; } = 180;

    /// <summary>
    /// Seconds one OpenPanel request may take.
    /// </summary>
    public int RequestTimeoutSeconds { get; set; } = 60;
}
