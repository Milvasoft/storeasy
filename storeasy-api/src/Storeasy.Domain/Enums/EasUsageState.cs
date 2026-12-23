using System.ComponentModel;

namespace Storeasy.Domain.Enums;

/// <summary>
/// How much of the EAS builds included in an Expo account's plan is used.
/// </summary>
public enum EasUsageState : byte
{
    /// <summary>
    /// The usage could not be read, or the plan names no limit.
    /// </summary>
    [Description("Unknown")]
    Unknown = 0,

    /// <summary>
    /// Below 80 percent.
    /// </summary>
    [Description("Available")]
    Available = 1,

    /// <summary>
    /// 80 percent or more is used.
    /// </summary>
    [Description("Almost used up")]
    AlmostUsedUp = 2,

    /// <summary>
    /// Nothing is left: the next build is charged, or refused by Expo on the free plan.
    /// </summary>
    [Description("Used up")]
    UsedUp = 3,
}
