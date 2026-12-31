using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete;
using Storeasy.Domain.Apps;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Storefronts;

/// <summary>
/// Downloads of a version from the organization's own store in a day. Nothing about who downloaded is kept. The rows stay
/// when the release or the app leaves the store: the marketing figures of the past do not change.
/// </summary>
[Table(TableNames.StorefrontDownloadDays)]
[Index(nameof(AppId), nameof(VersionCode), nameof(Date), IsUnique = true)]
[Index(nameof(OrganizationId), nameof(Date))]
public class StorefrontDownloadDay : BaseEntity<long>
{
    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// The storeasy app.
    /// </summary>
    public int AppId { get; set; }

    /// <summary>
    /// Version code downloaded.
    /// </summary>
    public long VersionCode { get; set; }

    /// <summary>
    /// Day (UTC).
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// Downloads started.
    /// </summary>
    public long Downloads { get; set; }

    /// <summary>
    /// App navigation.
    /// </summary>
    [ForeignKey(nameof(AppId))]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public virtual App App { get; set; }
}
