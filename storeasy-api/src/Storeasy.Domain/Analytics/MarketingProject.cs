using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using Storeasy.Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// One product shown as one row on the marketing screen, put together from whatever it consists of: apps, sites, package
/// groups and packages. What belongs to no project has a row of its own, so a project is only needed to bring several
/// parts together or to give them another name.
/// </summary>
[Table(TableNames.MarketingProjects)]
[Index(nameof(OrganizationId), nameof(Name), IsUnique = true)]
public class MarketingProject : AuditableEntity<int>
{
    /// <summary>
    /// Maximum length of <see cref="Name"/>.
    /// </summary>
    public const int NameMaxLength = 200;

    /// <summary>
    /// Most parts of one project.
    /// </summary>
    public const int MaxParts = 200;

    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Name shown on the marketing screen.
    /// </summary>
    [Required]
    [MaxLength(NameMaxLength)]
    public string Name { get; set; }

    /// <summary>
    /// Its parts. One that was deleted since is ignored; a part belongs to one project.
    /// </summary>
    [Column(TypeName = "jsonb")]
    public List<MarketingPart> Parts { get; set; } = [];
}

/// <summary>
/// A part of a <see cref="MarketingProject"/>.
/// </summary>
public class MarketingPart
{
    /// <summary>
    /// What it is.
    /// </summary>
    public MarketingPartKind Kind { get; set; }

    /// <summary>
    /// Id of the app, site, package group or package.
    /// </summary>
    public int Id { get; set; }
}
