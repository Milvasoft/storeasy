using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Eas;

/// <summary>
/// EAS build settings of an organization. An organization without a row uses the defaults. Kept apart from
/// <see cref="ExpoConnection"/>, so removing or replacing the token never turns the protection off.
/// </summary>
[Table(TableNames.EasSettings)]
[Index(nameof(OrganizationId), IsUnique = true)]
public class EasSetting : AuditableEntity<int>
{
    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Whether a build start is refused once the included EAS build credits are used up, that is when the build would be
    /// charged. On by default.
    /// </summary>
    public bool BlockPaidBuilds { get; set; } = true;
}
