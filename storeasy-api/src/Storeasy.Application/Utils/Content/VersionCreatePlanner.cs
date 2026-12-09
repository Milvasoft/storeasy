using Storeasy.Domain.Content;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Storeasy.Application.Utils.Content;

/// <summary>
/// Plans creating a new App Store version: the checks App Store Connect would refuse anyway (an open version on the
/// platform, a version string that is not a dotted number or not higher than the newest one) fail the plan early.
/// </summary>
public static partial class VersionCreatePlanner
{
    /// <summary>
    /// App Store platforms a version can be created for.
    /// </summary>
    public static readonly IReadOnlyList<string> Platforms = ["IOS", "MAC_OS", "TV_OS", "VISION_OS"];

    /// <summary>
    /// Release types App Store Connect accepts on a new version.
    /// </summary>
    public static readonly IReadOnlyList<string> ReleaseTypes = ["MANUAL", "AFTER_APPROVAL", "SCHEDULED"];

    /// <summary>
    /// States of a version that is not live yet (editable, in review or waiting for release): App Store Connect allows one per platform.
    /// </summary>
    public static readonly IReadOnlySet<string> OpenStates = new HashSet<string>(StringComparer.Ordinal)
    {
        "PREPARE_FOR_SUBMISSION",
        "DEVELOPER_REJECTED",
        "REJECTED",
        "METADATA_REJECTED",
        "WAITING_FOR_REVIEW",
        "INVALID_BINARY",
        "WAITING_FOR_EXPORT_COMPLIANCE",
        "READY_FOR_REVIEW",
        "IN_REVIEW",
        "ACCEPTED",
        "PENDING_APPLE_RELEASE",
        "PENDING_DEVELOPER_RELEASE",
        "PROCESSING_FOR_DISTRIBUTION",
    };

    /// <summary>
    /// Whether <paramref name="versionString"/> is a version App Store Connect accepts: one to three dot separated numbers.
    /// </summary>
    /// <param name="versionString"></param>
    /// <returns></returns>
    public static bool IsValidVersionString(string versionString) => versionString != null && VersionPattern().IsMatch(versionString);

    /// <summary>
    /// Compares two dotted version strings number by number; missing parts count as zero (1.3 equals 1.3.0).
    /// </summary>
    /// <param name="left"></param>
    /// <param name="right"></param>
    /// <returns></returns>
    public static int CompareVersions(string left, string right)
    {
        var a = Parts(left);
        var b = Parts(right);

        for (var i = 0; i < Math.Max(a.Length, b.Length); i++)
        {
            var compared = (i < a.Length ? a[i] : 0).CompareTo(i < b.Length ? b[i] : 0);

            if (compared != 0)
                return compared;
        }

        return 0;
    }

    /// <summary>
    /// The open version of <paramref name="platform"/> in <paramref name="snapshot"/>, or null.
    /// </summary>
    /// <param name="snapshot"></param>
    /// <param name="platform"></param>
    /// <returns></returns>
    public static StoreVersionState OpenVersion(StoreContentSnapshot snapshot, string platform)
        => snapshot.Versions.FirstOrDefault(v => v.Platform == platform && v.State != null && OpenStates.Contains(v.State));

    /// <summary>
    /// The highest version string of <paramref name="platform"/> in <paramref name="snapshot"/>, or null when it has none.
    /// </summary>
    /// <param name="snapshot"></param>
    /// <param name="platform"></param>
    /// <returns></returns>
    public static string LatestVersion(StoreContentSnapshot snapshot, string platform)
    {
        string latest = null;

        foreach (var version in snapshot.Versions.Where(v => v.Platform == platform && IsValidVersionString(v.VersionString)))
        {
            if (latest == null || CompareVersions(version.VersionString, latest) > 0)
                latest = version.VersionString;
        }

        return latest;
    }

    /// <summary>
    /// Why a version of <paramref name="versionString"/> cannot be created on <paramref name="platform"/>: a message key and
    /// the detail it names, or null when it can.
    /// </summary>
    /// <param name="snapshot"></param>
    /// <param name="platform"></param>
    /// <param name="versionString"></param>
    /// <returns></returns>
    public static (string ErrorKey, string Detail)? Check(StoreContentSnapshot snapshot, string platform, string versionString)
    {
        if (!IsValidVersionString(versionString))
            return (MessageKey.VersionStringInvalid, versionString ?? string.Empty);

        if (OpenVersion(snapshot, platform) is { } open)
            return (MessageKey.VersionStillOpen, $"{open.VersionString} ({platform}, {open.State})");

        var latest = LatestVersion(snapshot, platform);

        if (latest != null && CompareVersions(versionString, latest) <= 0)
            return (MessageKey.VersionNotHigher, $"{latest} ({platform})");

        return null;
    }

    /// <summary>
    /// The plan creating <paramref name="change"/>; <paramref name="buildNumber"/> names the attached build, when there is one.
    /// </summary>
    /// <param name="snapshot"></param>
    /// <param name="change"></param>
    /// <param name="buildNumber"></param>
    /// <returns></returns>
    public static PlanDraft Plan(StoreContentSnapshot snapshot, VersionCreateChange change, string buildNumber)
    {
        var latest = LatestVersion(snapshot, change.Platform);
        var items = new List<PlanItem>
        {
            new() { Group = ContentGroups.Version, Field = "versionString", Before = latest, After = $"new version {change.VersionString} ({change.Platform})", Action = ChangeAction.Create },
        };

        if (change.Copyright != null)
            items.Add(new PlanItem { Group = ContentGroups.Version, Field = "copyright", After = change.Copyright, Action = ChangeAction.Create });

        if (change.ReleaseType != null)
        {
            var date = change.EarliestReleaseDate?.ToUniversalTime().ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);

            items.Add(new PlanItem { Group = ContentGroups.Version, Field = "releaseType", After = date == null ? change.ReleaseType : $"{change.ReleaseType} {date}", Action = ChangeAction.Create });
        }

        if (change.BuildId != null)
            items.Add(new PlanItem { Group = ContentGroups.Build, Field = "build", After = buildNumber ?? change.BuildId, Action = ChangeAction.Create });

        return new PlanDraft
        {
            Kind = ChangePlanKind.AppStoreVersionCreate,
            Title = $"New version {change.VersionString} ({change.Platform})",
            VersionString = change.VersionString,
            Items = items,
            Calls = [new PlanCall { Method = "POST", Path = "/v1/appStoreVersions", Target = $"{change.VersionString} ({change.Platform})" }],
            Changes = new ContentChangeSet { NewVersion = change },
        };
    }

    private static int[] Parts(string version)
        => [.. (version ?? string.Empty).Split('.', StringSplitOptions.RemoveEmptyEntries).Select(p => int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0)];

    [GeneratedRegex(@"^\d{1,9}(\.\d{1,9}){0,2}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex VersionPattern();
}
