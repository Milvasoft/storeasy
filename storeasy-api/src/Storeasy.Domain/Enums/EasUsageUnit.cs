using System.ComponentModel;

namespace Storeasy.Domain.Enums;

/// <summary>
/// What the used and limit values of an EAS build usage count.
/// </summary>
public enum EasUsageUnit : byte
{
    /// <summary>
    /// Builds.
    /// </summary>
    [Description("Builds")]
    Builds = 1,

    /// <summary>
    /// US cents of the plan's build credit.
    /// </summary>
    [Description("Credit (US cents)")]
    CreditCents = 2,
}
