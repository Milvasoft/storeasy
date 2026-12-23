using Storeasy.Domain.Enums;

namespace Storeasy.Application.Dtos.EasDtos;

/// <summary>
/// The EAS build settings of an organization.
/// </summary>
public class EasSettingsDto
{
    /// <summary>Whether a build that would be charged is refused.</summary>
    public bool BlockPaidBuilds { get; set; } = true;
}

/// <summary>
/// The EAS builds used in the current billing period of the Expo account that owns the linked project.
/// </summary>
public class EasUsageDto
{
    /// <summary>Unknown, available, almost used up (from 80 percent) or used up.</summary>
    public EasUsageState State { get; set; }

    /// <summary>Expo account.</summary>
    public string AccountName { get; set; }

    /// <summary>Plan name as Expo reports it.</summary>
    public string PlanName { get; set; }

    /// <summary>Whether it is the free plan, whose builds Expo refuses instead of charging.</summary>
    public bool FreePlan { get; set; }

    /// <summary>What the values count: builds, or US cents of the plan's build credit.</summary>
    public EasUsageUnit Unit { get; set; } = EasUsageUnit.Builds;

    /// <summary>Used, in the unit; null when unknown.</summary>
    public double? Used { get; set; }

    /// <summary>Included in the plan, in the unit; null when unknown.</summary>
    public double? Limit { get; set; }

    /// <summary>Used share, 0 to 100 (rounded down); null when unknown.</summary>
    public int? Percent { get; set; }

    /// <summary>Per platform values, when the plan has platform limits (always builds).</summary>
    public List<EasPlatformUsageDto> Platforms { get; set; } = [];

    /// <summary>Builds storeasy knows of that may not be in the used value yet; the start check adds them.</summary>
    public int PendingBuilds { get; set; }

    /// <summary>Charged so far in this period beyond the plan, in US cents.</summary>
    public double OverageCostCents { get; set; }

    /// <summary>Start of the billing period.</summary>
    public DateTime? PeriodStart { get; set; }

    /// <summary>When the included builds are renewed.</summary>
    public DateTime? ResetDate { get; set; }

    /// <summary>The account's billing page on expo.dev.</summary>
    public string BillingUrl { get; set; }

    /// <summary>When Expo was asked.</summary>
    public DateTime? ReadDate { get; set; }

    /// <summary>Why the usage is unknown.</summary>
    public string Note { get; set; }

    /// <summary>Whether the organization refuses builds that would be charged.</summary>
    public bool BlockPaidBuilds { get; set; } = true;

    /// <summary>The choices of a start (iOS, Android, both) that no longer fit into the included builds.</summary>
    public List<EasPlatform> OverLimit { get; set; } = [];

    /// <summary>The choices of a start for which it cannot be told whether they are charged.</summary>
    public List<EasPlatform> Uncertain { get; set; } = [];
}

/// <summary>
/// The builds of one platform in the current billing period.
/// </summary>
public class EasPlatformUsageDto
{
    /// <summary>Platform.</summary>
    public EasPlatform Platform { get; set; }

    /// <summary>Builds used.</summary>
    public double Used { get; set; }

    /// <summary>Builds included.</summary>
    public double Limit { get; set; }
}
