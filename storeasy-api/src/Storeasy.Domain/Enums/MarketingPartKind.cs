using System.ComponentModel;

namespace Storeasy.Domain.Enums;

/// <summary>
/// What a marketing project is made of.
/// </summary>
public enum MarketingPartKind
{
    /// <summary>An app of the organization, with its sites and packages.</summary>
    [Description("App")]
    App = 1,

    /// <summary>A website followed through OpenPanel.</summary>
    [Description("Site")]
    Site = 2,

    /// <summary>A group of packages released together.</summary>
    [Description("Package group")]
    PackageGroup = 3,

    /// <summary>A package on a registry.</summary>
    [Description("Package")]
    Package = 4,
}
