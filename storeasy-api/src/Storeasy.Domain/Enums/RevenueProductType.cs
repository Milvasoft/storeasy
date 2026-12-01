using System.ComponentModel;

namespace Storeasy.Domain.Enums;

/// <summary>
/// What a revenue row was sold for.
/// </summary>
public enum RevenueProductType : byte
{
    /// <summary>
    /// The app itself (a paid or free download).
    /// </summary>
    [Description("App")]
    App = 1,

    /// <summary>
    /// A one time in-app purchase.
    /// </summary>
    [Description("In-app purchase")]
    InApp = 2,

    /// <summary>
    /// A subscription (auto-renewable or not).
    /// </summary>
    [Description("Subscription")]
    Subscription = 3,

    /// <summary>
    /// Anything else the report names.
    /// </summary>
    [Description("Other")]
    Other = 4,
}
