using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Organizations;

/// <summary>
/// A team that owns store connections and apps. Every store record, job and audit row belongs to exactly one
/// organization, and a user reaches them only through an <see cref="OrganizationMember"/> row.
/// </summary>
[Table(TableNames.Organizations)]
[Index(nameof(Slug), IsUnique = true)]
public class Organization : FullAuditableEntity<int>
{
    /// <summary>
    /// Column length of <see cref="Name"/>; the validators use the same limit.
    /// </summary>
    public const int NameMaxLength = 100;

    /// <summary>
    /// Column length of <see cref="Slug"/>; the validators use the same limit.
    /// </summary>
    public const int SlugMaxLength = 60;

    /// <summary>
    /// Default of <see cref="AuditRetentionDays"/>.
    /// </summary>
    public const int DefaultAuditRetentionDays = 365;

    /// <summary>
    /// The audit log retention choices (design 15.20).
    /// </summary>
    public static readonly int[] AuditRetentionChoices = [90, 180, 365, 730];

    /// <summary>
    /// Display name.
    /// </summary>
    [MaxLength(NameMaxLength)]
    public string Name { get; set; }

    /// <summary>
    /// URL friendly unique key (lower case letters, digits and hyphens).
    /// </summary>
    [MaxLength(SlugMaxLength)]
    public string Slug { get; set; }

    /// <summary>
    /// How many days audit log entries are kept; older ones are deleted every night.
    /// </summary>
    public int AuditRetentionDays { get; set; } = DefaultAuditRetentionDays;

    /// <summary>
    /// Default language of the organization's store texts (e.g. tr-TR); null when not chosen.
    /// </summary>
    [MaxLength(10)]
    public string DefaultLocale { get; set; }

    /// <summary>
    /// ISO 4217 currency the dashboard reports revenue in (USD by default).
    /// </summary>
    [MaxLength(3)]
    public string ReportingCurrency { get; set; } = "USD";

    /// <summary>
    /// Object key of the organization's logo in the file storage (a square PNG written by the API, see
    /// <see cref="OrganizationLogoRules"/>); null when the organization has no logo and shows its initial. Every upload
    /// gets a fresh key, so a new logo never hides behind a cached old one.
    /// </summary>
    [MaxLength(OrganizationLogoRules.ObjectKeyMaxLength)]
    public string LogoKey { get; set; }

    /// <summary>
    /// When the current logo was set (UTC); null without a logo.
    /// </summary>
    public DateTime? LogoUpdateDate { get; set; }

    /// <summary>
    /// Members of the organization.
    /// </summary>
    public virtual List<OrganizationMember> Members { get; set; }
}
