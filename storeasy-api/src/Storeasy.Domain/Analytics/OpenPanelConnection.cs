using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using Storeasy.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// The organization's OpenPanel (at most one): the address of its API and a root client that reads every project of the
/// OpenPanel organization. The client secret is sealed with the same envelope encryption as store connection secrets and
/// never returned.
/// </summary>
[Table(TableNames.OpenPanelConnections)]
[Index(nameof(OrganizationId), IsUnique = true)]
public class OpenPanelConnection : AuditableEntity<int>
{
    /// <summary>
    /// Maximum length of <see cref="BaseUrl"/>.
    /// </summary>
    public const int BaseUrlMaxLength = 500;

    /// <summary>
    /// Maximum length of <see cref="ClientId"/>.
    /// </summary>
    public const int ClientIdMaxLength = 100;

    /// <summary>
    /// Maximum length of <see cref="LastVerifyError"/>.
    /// </summary>
    public const int ErrorMaxLength = 500;

    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Address of the OpenPanel API, without a slash at the end (for example <c>https://openpanel.example.com/api</c>).
    /// </summary>
    [Required]
    [MaxLength(BaseUrlMaxLength)]
    public string BaseUrl { get; set; }

    /// <summary>
    /// Client id; not a secret.
    /// </summary>
    [Required]
    [MaxLength(ClientIdMaxLength)]
    public string ClientId { get; set; }

    /// <summary>
    /// Client secret sealed with the data key.
    /// </summary>
    public byte[] EncryptedSecret { get; set; }

    /// <summary>
    /// Data key sealed with the master key.
    /// </summary>
    public byte[] EncryptedDataKey { get; set; }

    /// <summary>
    /// Master key version.
    /// </summary>
    public int KeyVersion { get; set; }

    /// <summary>
    /// Whether every project of OpenPanel gets a site here by itself, new ones at the next read.
    /// </summary>
    public bool FollowProjects { get; set; }

    /// <summary>
    /// OpenPanel projects whose site was removed here: <see cref="FollowProjects"/> does not bring them back.
    /// </summary>
    [Column(TypeName = "jsonb")]
    public List<string> IgnoredProjectIds { get; set; }

    /// <summary>
    /// Result of the last check.
    /// </summary>
    public ConnectionStatus Status { get; set; }

    /// <summary>
    /// When OpenPanel last accepted the client.
    /// </summary>
    public DateTime? LastVerifiedDate { get; set; }

    /// <summary>
    /// Why the last check or read failed.
    /// </summary>
    [MaxLength(ErrorMaxLength)]
    public string LastVerifyError { get; set; }
}
