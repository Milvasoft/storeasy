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

    /// <summary>
    /// Seconds waited before the one repeat of a request OpenPanel refused because of too many requests (it counts them per 10
    /// seconds). An organization with many sites reaches that limit during a read.
    /// </summary>
    public int BusyPauseSeconds { get; set; } = 11;
}
