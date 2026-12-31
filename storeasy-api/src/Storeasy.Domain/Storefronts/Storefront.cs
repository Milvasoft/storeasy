using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using Storeasy.Domain.Organizations;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Storefronts;

/// <summary>
/// The organization's own app store: a page where people download its Android packages without Google Play
/// (docs/own-store.md). An organization has at most one.
/// </summary>
[Table(TableNames.Storefronts)]
[Index(nameof(OrganizationId), IsUnique = true)]
[Index(nameof(Slug), IsUnique = true)]
public class Storefront : AuditableEntity<int>
{
    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Address of the store page (<c>/store/{slug}</c>).
    /// </summary>
    [Required]
    [MaxLength(StorefrontRules.SlugMaxLength)]
    public string Slug { get; set; }

    /// <summary>
    /// Name on the store page.
    /// </summary>
    [Required]
    [MaxLength(StorefrontRules.TitleMaxLength)]
    public string Title { get; set; }

    /// <summary>
    /// Text under the name; optional.
    /// </summary>
    [MaxLength(StorefrontRules.TextMaxLength)]
    public string Description { get; set; }

    /// <summary>
    /// False while only members can open the store.
    /// </summary>
    public bool IsOpen { get; set; }

    /// <summary>
    /// Organization navigation.
    /// </summary>
    [ForeignKey(nameof(OrganizationId))]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public virtual Organization Organization { get; set; }

    /// <summary>
    /// Apps of the store.
    /// </summary>
    public virtual List<StorefrontApp> Apps { get; set; }
}
