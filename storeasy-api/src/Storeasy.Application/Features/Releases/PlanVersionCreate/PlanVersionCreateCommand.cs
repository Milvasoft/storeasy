using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.ContentDtos;
using Storeasy.Application.Utils.Content;

namespace Storeasy.Application.Features.Releases.PlanVersionCreate;

/// <summary>
/// Plans creating a new App Store version (for example 1.3.1 after 1.3.0 went live). The plan fails when the platform still
/// has an open version or the version string is not higher than the latest one; approving it needs the typed confirmation.
/// </summary>
[OrgAuth(OrgPermission.EditContent)]
public record PlanVersionCreateCommand : ICommand<ChangePlanDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Store record (App Store).
    /// </summary>
    public int StoreAppId { get; set; }

    /// <summary>
    /// IOS, MAC_OS, TV_OS or VISION_OS; empty for the platform of the store record's current version.
    /// </summary>
    public string Platform { get; set; }

    /// <summary>
    /// New version string, for example 1.3.1.
    /// </summary>
    public string VersionString { get; set; }

    /// <summary>
    /// Copyright line; empty keeps what App Store Connect copies from the previous version.
    /// </summary>
    public string Copyright { get; set; }

    /// <summary>
    /// Release type; empty keeps the App Store Connect default.
    /// </summary>
    public ReleaseType? ReleaseType { get; set; }

    /// <summary>
    /// Earliest release date, needed by a scheduled release.
    /// </summary>
    public DateTime? EarliestReleaseDate { get; set; }

    /// <summary>
    /// storeasy build id (from builds) to attach to the new version; empty for none.
    /// </summary>
    public long? BuildId { get; set; }

    /// <summary>
    /// Only make the plan (default). False approves it right away with the same checks as an approval.
    /// </summary>
    public bool DryRun { get; set; } = true;

    /// <summary>
    /// Typed confirmation ("app name version"), needed when <see cref="DryRun"/> is false.
    /// </summary>
    public string Confirm { get; set; }
}
