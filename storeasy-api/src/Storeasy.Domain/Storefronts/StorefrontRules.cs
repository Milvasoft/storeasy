namespace Storeasy.Domain.Storefronts;

/// <summary>
/// Limits of the organization's own store (docs/own-store.md).
/// </summary>
public static class StorefrontRules
{
    /// <summary>
    /// Shortest store address.
    /// </summary>
    public const int SlugMinLength = 3;

    /// <summary>
    /// Longest store or app address.
    /// </summary>
    public const int SlugMaxLength = 40;

    /// <summary>
    /// Longest store title and app name.
    /// </summary>
    public const int TitleMaxLength = 100;

    /// <summary>
    /// Longest one line summary.
    /// </summary>
    public const int SummaryMaxLength = 120;

    /// <summary>
    /// Longest description and release notes.
    /// </summary>
    public const int TextMaxLength = 4000;

    /// <summary>
    /// Most screenshots of an app.
    /// </summary>
    public const int MaxScreenshots = 8;

    /// <summary>
    /// Releases shown on the public page.
    /// </summary>
    public const int PublicReleaseCount = 10;

    /// <summary>
    /// The content type phones install.
    /// </summary>
    public const string ApkContentType = "application/vnd.android.package-archive";

    /// <summary>
    /// How long a download link works.
    /// </summary>
    public static readonly TimeSpan DownloadLifetime = TimeSpan.FromHours(1);

    /// <summary>
    /// Whether <paramref name="slug"/> can be the address of a store: lower case letters, digits and single hyphens, not at
    /// the ends.
    /// </summary>
    /// <param name="slug"></param>
    /// <returns></returns>
    public static bool IsSlug(string slug)
        => slug is { Length: >= SlugMinLength and <= SlugMaxLength }
           && slug[0] != '-' && slug[^1] != '-'
           && !slug.Contains("--", StringComparison.Ordinal)
           && slug.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-');

    /// <summary>
    /// The address of an app named <paramref name="name"/> among the <paramref name="taken"/> ones: "app" when the name has
    /// no usable letters, a number behind it when the address is used.
    /// </summary>
    /// <param name="name"></param>
    /// <param name="taken"></param>
    /// <returns></returns>
    public static string AppSlug(string name, IReadOnlyCollection<string> taken)
    {
        var slug = Organizations.OrgRoleRules.ToSlug(name);

        // Room for the number behind it.
        if (slug.Length > SlugMaxLength - 5)
            slug = slug[..(SlugMaxLength - 5)].TrimEnd('-');

        if (slug.Length == 0)
            slug = "app";

        var free = slug;

        for (var number = 2; taken.Contains(free); number++)
            free = $"{slug}-{number}";

        return free;
    }

    /// <summary>
    /// Whether phones accept a package signed with <paramref name="next"/> as an update of one signed with
    /// <paramref name="previous"/>: they share a certificate. A rotated key keeps its old certificates in the package.
    /// </summary>
    /// <param name="previous"></param>
    /// <param name="next"></param>
    /// <returns></returns>
    public static bool SameSigner(IReadOnlyCollection<string> previous, IReadOnlyCollection<string> next)
        => next.Any(n => previous.Contains(n, StringComparer.OrdinalIgnoreCase));
}
