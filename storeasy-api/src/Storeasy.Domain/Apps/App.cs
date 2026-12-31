using Microsoft.EntityFrameworkCore;
using Milvasoft.Attributes.Annotations;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using Storeasy.Domain.JsonModels;
using Storeasy.Domain.Organizations;
using Storeasy.Domain.Storefronts;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Apps;

/// <summary>
/// A storeasy app: one product that lives in one, two or all three stores. Its store records (<see cref="StoreApps"/>,
/// at most one per store) carry the store specific identifiers; nothing store specific is kept here.
/// </summary>
[Table(TableNames.Apps)]
[Index(nameof(OrganizationId))]
public class App : FullAuditableEntity<int>
{
    /// <summary>
    /// Column length of <see cref="Name"/>.
    /// </summary>
    public const int NameMaxLength = 200;

    /// <summary>
    /// Column length of <see cref="IconUrl"/>.
    /// </summary>
    public const int IconUrlMaxLength = 1000;

    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Display name (the store name of the first record by default).
    /// </summary>
    [Filterable]
    [MaxLength(NameMaxLength)]
    public string Name { get; set; }

    /// <summary>
    /// Icon address, when known. The app sync job fills it from the stores and never clears it.
    /// </summary>
    [MaxLength(IconUrlMaxLength)]
    public string IconUrl { get; set; }

    /// <summary>
    /// What the rules catalog needs to know about the app that the stores do not report (device families, regions,
    /// features). Null until a member fills it.
    /// </summary>
    [Column(TypeName = "jsonb")]
    public AppProfile Profile { get; set; }

    /// <summary>
    /// UTC instant a member hid the app from the apps list; null while it is shown. Only a member changes it (sync never
    /// writes it), so a hidden app stays hidden when its records are read from the store again.
    /// </summary>
    public DateTime? HiddenDate { get; set; }

    /// <summary>
    /// UTC instant a member muted the app's alerts; null while they are on. A muted app stays everywhere (apps list, its
    /// pages, builds, rejection records) and keeps syncing, but the alerting surfaces leave it out: the live activity
    /// board and its attention items, and the notifications, e-mails, web pushes and live events sent to members about
    /// it. Only a member changes it (sync never writes it).
    /// </summary>
    public DateTime? AlertsMutedDate { get; set; }

    /// <summary>
    /// Place of the app in the organization's apps list, set when a member reorders the list (0 is the first). Null for
    /// an app that was never placed; those follow the placed apps by name. Only a member changes it (sync never writes it).
    /// </summary>
    public int? DisplayOrder { get; set; }

    /// <summary>
    /// Store records of the app.
    /// </summary>
    public virtual List<StoreApp> StoreApps { get; set; }

    /// <summary>
    /// Its page in the organization's own store; null when it is not there.
    /// </summary>
    public virtual StorefrontApp StorefrontApp { get; set; }

    /// <summary>
    /// Navigation property of the organization.
    /// </summary>
    public virtual Organization Organization { get; set; }
}
