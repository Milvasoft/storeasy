namespace Storeasy.Application.Utils.Models;

/// <summary>
/// Settings of the organizations' own stores (docs/own-store.md).
/// </summary>
public class StorefrontOptions
{
    /// <summary>
    /// Configuration section.
    /// </summary>
    public const string SectionName = "Storeasy:Storefront";

    /// <summary>
    /// MultiTenant only: ids of the organizations that may create a store. A platform administrator may create one for any
    /// organization they belong to. On a single team server the team may always create its store.
    /// </summary>
    public List<int> Organizations { get; set; } = [];
}
