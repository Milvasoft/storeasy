using System.ComponentModel;

namespace Storeasy.Domain.Enums;

/// <summary>
/// What a marketing project is made of. 3 and 4 were package groups and packages: projects saved back then may still hold
/// them, they are ignored, and the numbers must not be used again.
/// </summary>
public enum MarketingPartKind
{
    /// <summary>An app of the organization, with its sites.</summary>
    [Description("App")]
    App = 1,

    /// <summary>A website followed through OpenPanel.</summary>
    [Description("Site")]
    Site = 2,
}
