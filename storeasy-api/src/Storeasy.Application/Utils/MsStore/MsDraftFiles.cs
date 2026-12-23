using Storeasy.Domain.Assets;
using Storeasy.Domain.Intake;

namespace Storeasy.Application.Utils.MsStore;

/// <summary>
/// Finds the files of a deleted draft in storeasy's storage: the asset storeasy uploaded them from, or the package an
/// intake session received for the same store record. A file counts only when its object still exists, because the
/// retention job deletes old packages.
/// </summary>
public static class MsDraftFiles
{
    private static readonly string[] _architectures = ["arm64", "x64", "x86", "arm"];

    /// <summary>
    /// Fills <see cref="MsDraftFile.EntryName"/> and <see cref="MsDraftFile.ObjectKey"/> of the files storeasy still has.
    /// </summary>
    /// <param name="organizationId"></param>
    /// <param name="storeAppId"></param>
    /// <param name="files"></param>
    /// <param name="repositories"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public static async Task ResolveAsync(int organizationId, int storeAppId, IReadOnlyCollection<MsDraftFile> files, MsChangeRepositories repositories, CancellationToken cancellationToken)
    {
        if (files.Count == 0 || !repositories.Files.IsConfigured)
            return;

        var assetIds = files.Select(f => AssetIdOf(f.FileName)).OfType<long>().Distinct().ToList();
        var assets = assetIds.Count == 0
            ? []
            : await repositories.Assets.GetAllAsync(a => assetIds.Contains(a.Id) && a.OrganizationId == organizationId && a.Status == AssetStatus.Uploaded,
                                                    projection: a => new Asset { Id = a.Id, FileName = a.FileName, ObjectKey = a.ObjectKey },
                                                    cancellationToken: cancellationToken);

        var sessions = files.Any(f => f.IsPackage)
            ? await repositories.Sessions.GetAllAsync(s => s.OrganizationId == organizationId
                                                           && s.StoreAppId == storeAppId
                                                           && !s.PackageDeleted
                                                           && s.ObjectKey != null
                                                           && s.Status != ArtifactSessionStatus.Uploading
                                                           && s.Status != ArtifactSessionStatus.Rejected,
                                                      projection: s => new ArtifactSession { Id = s.Id, FileName = s.FileName, Sha256 = s.Sha256, ObjectKey = s.ObjectKey, Package = s.Package },
                                                      cancellationToken: cancellationToken)
            : [];

        foreach (var file in files)
        {
            foreach (var (entryName, objectKey) in Candidates(file, files, assets, sessions))
            {
                if (await repositories.Files.GetObjectInfoAsync(objectKey, cancellationToken) == null)
                    continue;

                (file.EntryName, file.ObjectKey) = (entryName, objectKey);
                break;
            }
        }
    }

    /// <summary>
    /// Stored files that may be <paramref name="file"/>, the surest first: the asset its name carries, then intake packages
    /// with the same name, then the only intake package of the same version and architecture.
    /// </summary>
    /// <param name="file"></param>
    /// <param name="files">All files looked for; a version shared by two of them says nothing.</param>
    /// <param name="assets"></param>
    /// <param name="sessions"></param>
    /// <returns></returns>
    public static IEnumerable<(string EntryName, string ObjectKey)> Candidates(MsDraftFile file, IReadOnlyCollection<MsDraftFile> files, IReadOnlyCollection<Asset> assets, IReadOnlyCollection<ArtifactSession> sessions)
    {
        var folder = file.IsPackage ? MsSubmissionJson.PackagesFolder : MsSubmissionJson.ImagesFolder;
        var assetId = AssetIdOf(file.FileName);
        var asset = assets.FirstOrDefault(a => a.Id == assetId && MsSubmissionJson.ZipEntryName(folder, a.Id, a.FileName) == file.FileName);

        if (asset != null)
            yield return (file.FileName, asset.ObjectKey);

        if (!file.IsPackage)
            yield break;

        var name = SafeName(PlainName(file.FileName));
        var named = sessions.Where(s => string.Equals(SafeName(s.FileName), name, StringComparison.OrdinalIgnoreCase)
                                        && (file.Version == null || s.Package?.VersionName == null || s.Package.VersionName == file.Version))
                            .OrderByDescending(s => s.Id)
                            .ToList();

        foreach (var session in named)
            yield return (SessionEntryName(session), session.ObjectKey);

        if (file.Version == null || files.Count(f => f.IsPackage && f.Version == file.Version) > 1)
            yield break;

        var versioned = sessions.Where(s => s.Package?.VersionName == file.Version).OrderByDescending(s => s.Id).ToList();

        if (versioned.Select(s => s.Sha256).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 1)
            yield break;

        foreach (var session in versioned.Where(s => SameArchitecture(file.Architecture, s.FileName)))
            yield return (SessionEntryName(session), session.ObjectKey);
    }

    private static string SessionEntryName(ArtifactSession session) => $"{MsSubmissionJson.PackagesFolder}/s{session.Id}_{SafeName(session.FileName)}";

    private static string SafeName(string fileName) => PlainName(MsSubmissionJson.ZipEntryName(MsSubmissionJson.PackagesFolder, 0, fileName));

    /// <summary>
    /// File name without the folder and id storeasy puts before it.
    /// </summary>
    private static string PlainName(string fileName)
    {
        var name = Path.GetFileName(fileName ?? string.Empty);

        if (fileName?.StartsWith($"{MsSubmissionJson.PackagesFolder}/", StringComparison.Ordinal) != true)
            return name;

        var separator = name.IndexOf('_');

        return separator > 0 && name[..separator].TrimStart('s').All(char.IsAsciiDigit) ? name[(separator + 1)..] : name;
    }

    private static long? AssetIdOf(string fileName)
    {
        var separator = fileName?.IndexOf('/') ?? -1;
        var end = separator < 0 ? -1 : fileName.IndexOf('_', separator);

        return end > separator + 1 && long.TryParse(fileName.AsSpan(separator + 1, end - separator - 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id) ? id : null;
    }

    private static bool SameArchitecture(string architecture, string fileName)
    {
        var named = _architectures.FirstOrDefault(a => fileName?.Contains(a, StringComparison.OrdinalIgnoreCase) == true);

        return named == null
            ? string.IsNullOrEmpty(architecture) || architecture.Equals("neutral", StringComparison.OrdinalIgnoreCase)
            : named.Equals(architecture, StringComparison.OrdinalIgnoreCase);
    }
}
