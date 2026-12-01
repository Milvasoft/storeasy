namespace Storeasy.Application.Utils.Models;

/// <summary>
/// Settings of revenue (<c>Storeasy:Revenue</c>). Tests point the addresses at fakes.
/// </summary>
public class RevenueOptions
{
    /// <summary>
    /// Configuration section.
    /// </summary>
    public const string SectionName = "Storeasy:Revenue";

    /// <summary>
    /// ECB reference rates of the last 90 days.
    /// </summary>
    public string EuroRatesUrl { get; set; } = "https://www.ecb.europa.eu/stats/eurofxref/eurofxref-hist-90d.xml";

    /// <summary>
    /// RevenueCat API v2.
    /// </summary>
    public string RevenueCatBaseUrl { get; set; } = "https://api.revenuecat.com/v2";

    /// <summary>
    /// Google Play service fee rate used to estimate proceeds from the estimated sales report until the month's earnings
    /// report arrives.
    /// </summary>
    public decimal PlayEstimatedServiceFee { get; set; } = 0.15m;

    /// <summary>
    /// Currency RevenueCat amounts are asked in (then converted with the ECB rates).
    /// </summary>
    public string RevenueCatCurrency { get; set; } = "USD";

    /// <summary>
    /// Days of RevenueCat daily revenue read the first time; later reads repeat the last week.
    /// </summary>
    public int RevenueCatBackfillDays { get; set; } = 90;

    /// <summary>
    /// Seconds one request may take.
    /// </summary>
    public int RequestTimeoutSeconds { get; set; } = 60;
}
