using Milvasoft.Localization.Resx.MissingKeys;
using Storeasy.Application;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.PermissionManager;
using Storeasy.Domain;
using Storeasy.Domain.Enums;
using Storeasy.Infrastructure;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;

namespace Storeasy.Api.AppStartup;

/// <summary>
/// Runs <see cref="MissingResxKeyFinder"/> with the key sources of this application.
/// Paths are resolved from the solution root (the folder containing <see cref="_solutionFileName"/>), so it works both
/// when the API runs (working directory is the project folder) and in unit tests (working directory is the bin folder).
/// </summary>
public static class ResxKeyCheck
{
    private const string _solutionFileName = "Storeasy.slnx";
    private const string _sourceFolderName = "src";
    private const string _globalPrefix = "Global.";
    private const string _permissionGroupPrefix = "PG.";

    // Must match the prefixes in GetActivityLogListQueryHandler, which localizes "Create/Update/Delete{Entity}" as "Global.{Entity}".
    private static readonly string[] _activityPrefixes = ["Create", "Update", "Delete"];

    /// <summary>
    /// Finds the missing keys and prints them to the console. Intended for API startup in development:
    /// when the source tree is not available (e.g. running inside a container) the check is skipped with a warning instead of throwing.
    /// </summary>
    /// <returns></returns>
    public static async Task PrintMissingKeysAsync()
    {
        IReadOnlyList<MissingResxKey> missingKeys;

        try
        {
            missingKeys = await FindMissingKeysAsync();
        }
        catch (Exception ex) when (ex is DirectoryNotFoundException or FileNotFoundException)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"(Milva Framework Warning) Missing resx key check skipped. {ex.Message}");
            Console.ResetColor();
            Console.WriteLine();

            return;
        }

        PrintToConsole(missingKeys);
    }

    /// <summary>
    /// Finds the keys that the application uses but are missing from the resx files of a culture. Every culture is checked on its own.
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns>Missing keys. Empty when nothing is missing.</returns>
    /// <exception cref="DirectoryNotFoundException">The solution root or the resx folder cannot be found.</exception>
    /// <exception cref="FileNotFoundException">The resx folder does not contain any .resx file.</exception>
    public static Task<IReadOnlyList<MissingResxKey>> FindMissingKeysAsync(CancellationToken cancellationToken = default)
    {
        var sourceFolderPath = Path.Combine(FindSolutionRootPath(), _sourceFolderName);

        var options = new MissingResxKeyOptions
        {
            ResourcesFolderPath = Path.Combine(sourceFolderPath, "Storeasy.Api", GlobalConstant.LocalizationResourcesFolderName, GlobalConstant.ResourcesFolderName),
            SourceFolderPath = sourceFolderPath,
            KeyConstantTypes = [typeof(MessageKey)],

            // EnumFormatter and ExportService localize enum values as "{EnumName}.{Value}".
            EnumAssemblies = [DomainAssembly.Assembly, ApplicationAssembly.Assembly, InfrastructureAssembly.Assembly],
            EnumFilter = enumType => enumType != typeof(UserActivity),
            ApplicationAssemblies = [DomainAssembly.Assembly, ApplicationAssembly.Assembly, InfrastructureAssembly.Assembly, PresentationAssembly.Assembly],
            AdditionalKeys = [.. GetUserActivityKeys(), .. GetPermissionKeys(), .. GetEntityKeys()]
        };

        return MissingResxKeyFinder.FindAsync(options, cancellationToken);
    }

    private static IEnumerable<string> GetUserActivityKeys()
        => from activityName in Enum.GetNames<UserActivity>()
           let activityPrefix = _activityPrefixes.FirstOrDefault(prefix => activityName.StartsWith(prefix, StringComparison.Ordinal))
           where activityPrefix != null
           select $"{_globalPrefix}{activityName[activityPrefix.Length..]}";

    /// <summary>
    /// GetPermissionListQueryHandler localizes "PG.{Permission}", "PG.{PermissionGroup}" and "{PermissionGroup}".
    /// </summary>
    private static IEnumerable<string> GetPermissionKeys()
    {
        foreach (var (permissionGroup, permissions) in PermissionCatalog.GetPermissionsAndGroups())
        {
            yield return permissionGroup;
            yield return $"{_permissionGroupPrefix}{permissionGroup}";

            foreach (var permission in permissions)
                yield return $"{_permissionGroupPrefix}{permission.Name}";
        }
    }

    private static IEnumerable<string> GetEntityKeys()
        => DomainAssembly.Assembly.GetExportedTypes()
                                  .Where(t => t.IsClass && !t.IsAbstract && t.GetCustomAttribute<TableAttribute>() != null)
                                  .Select(t => $"{_globalPrefix}{t.Name}");

    /// <summary>
    /// Finds the solution root by walking up from the application base directory and the current directory.
    /// </summary>
    private static string FindSolutionRootPath()
    {
        string[] startPaths = [AppContext.BaseDirectory, Directory.GetCurrentDirectory()];

        foreach (var startPath in startPaths)
        {
            var directory = new DirectoryInfo(startPath);

            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, _solutionFileName)))
                    return directory.FullName;

                directory = directory.Parent;
            }
        }

        throw new DirectoryNotFoundException($"'{_solutionFileName}' not found in any parent folder of '{AppContext.BaseDirectory}' or '{Directory.GetCurrentDirectory()}'.");
    }

    private static void PrintToConsole(IReadOnlyList<MissingResxKey> missingKeys)
    {
        if (missingKeys.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("(Milva Framework Info) No missing resx keys found. All good!");
            Console.ResetColor();
            Console.WriteLine();

            return;
        }

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("(Milva Framework Warning) Missing resx keys! The following key values were not found in the resx files:");

        foreach (var missingKeysInCulture in missingKeys.GroupBy(missingKey => missingKey.Culture))
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"{missingKeysInCulture.Key} ({missingKeysInCulture.Count()}):");
            Console.ForegroundColor = ConsoleColor.Red;

            foreach (var missingKey in missingKeysInCulture)
                Console.WriteLine($"  {missingKey.Key}");
        }

        Console.ResetColor();
        Console.WriteLine();
    }
}
