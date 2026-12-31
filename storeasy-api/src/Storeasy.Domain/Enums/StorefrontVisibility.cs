using System.ComponentModel;

namespace Storeasy.Domain.Enums;

/// <summary>
/// Who finds an app in the organization's own store.
/// </summary>
public enum StorefrontVisibility : byte
{
    /// <summary>
    /// Listed on the store page; anyone can download it.
    /// </summary>
    [Description("Everyone")]
    Public = 1,

    /// <summary>
    /// Not listed; anyone who has its link can download it.
    /// </summary>
    [Description("People with the link")]
    Link = 2,

    /// <summary>
    /// Only signed in members of the organization see it.
    /// </summary>
    [Description("Members")]
    Members = 3,
}
