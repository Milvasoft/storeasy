using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// Visits and Google Search results of a marketing site on one day, read from OpenPanel.
/// </summary>
[Table(TableNames.SiteTrafficDays)]
[Index(nameof(SiteId), nameof(Date), IsUnique = true)]
[Index(nameof(OrganizationId), nameof(Date))]
public class SiteTrafficDay : BaseEntity<long>
{
    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Marketing site.
    /// </summary>
    public int SiteId { get; set; }

    /// <summary>
    /// Day.
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// Visits (sessions). Unlike unique visitors they can be added up over days.
    /// </summary>
    public long Visits { get; set; }

    /// <summary>
    /// Pages viewed.
    /// </summary>
    public long PageViews { get; set; }

    /// <summary>
    /// Share of the visits that left after one page (0 to 1).
    /// </summary>
    public double BounceRate { get; set; }

    /// <summary>
    /// Average length of a visit in seconds.
    /// </summary>
    public double VisitSeconds { get; set; }

    /// <summary>
    /// Clicks on Google Search results; null when Search Console gave nothing for the day.
    /// </summary>
    public long? SearchClicks { get; set; }

    /// <summary>
    /// Times the site was shown in Google Search results.
    /// </summary>
    public long? SearchImpressions { get; set; }

    /// <summary>
    /// Average position in Google Search results (1 is the top).
    /// </summary>
    public double? SearchPosition { get; set; }

    /// <summary>
    /// The site.
    /// </summary>
    [ForeignKey(nameof(SiteId))]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public virtual MarketingSite Site { get; set; }
}
