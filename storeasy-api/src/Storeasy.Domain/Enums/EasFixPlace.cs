using System.ComponentModel;

namespace Storeasy.Domain.Enums;

/// <summary>
/// Where a problem found before an iOS build is fixed.
/// </summary>
public enum EasFixPlace : byte
{
    /// <summary>
    /// In storeasy or the repository.
    /// </summary>
    [Description("storeasy or the repository")]
    Storeasy = 0,

    /// <summary>
    /// The project's credentials on expo.dev.
    /// </summary>
    [Description("expo.dev")]
    Expo = 1,

    /// <summary>
    /// The App ID on developer.apple.com.
    /// </summary>
    [Description("developer.apple.com")]
    Apple = 2,
}
