using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using Storeasy.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// The organization's RevenueCat secret API key (v2), one per organization. Sealed with the same envelope encryption as
/// store connection secrets and never returned; only its last characters are shown.
/// </summary>
[Table(TableNames.RevenueCatConnections)]
[Index(nameof(OrganizationId), IsUnique = true)]
public class RevenueCatConnection : AuditableEntity<int>
{
    /// <summary>
    /// Maximum length of <see cref="Fingerprint"/>.
    /// </summary>
    public const int FingerprintMaxLength = 200;

    /// <summary>
    /// Maximum length of <see cref="LastVerifyError"/>.
    /// </summary>
    public const int ErrorMaxLength = 500;

    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// The end of the key and how many projects it reaches.
    /// </summary>
    [MaxLength(FingerprintMaxLength)]
    public string Fingerprint { get; set; }

    /// <summary>
    /// Secret sealed with the data key.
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
    /// Result of the last check.
    /// </summary>
    public ConnectionStatus Status { get; set; }

    /// <summary>
    /// When RevenueCat last accepted the key.
    /// </summary>
    public DateTime? LastVerifiedDate { get; set; }

    /// <summary>
    /// Why the last check or read failed.
    /// </summary>
    [MaxLength(ErrorMaxLength)]
    public string LastVerifyError { get; set; }
}
