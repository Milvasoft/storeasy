using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using Storeasy.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.Analytics;

/// <summary>
/// One of the organization's named RevenueCat secret API keys (v2). A key belongs to one RevenueCat project, so apps in
/// different projects need a key each. Sealed with the same envelope encryption as store connection secrets and never
/// returned; only its last characters are shown.
/// </summary>
[Table(TableNames.RevenueCatConnections)]
[Index(nameof(OrganizationId), nameof(Name), IsUnique = true)]
[Index(nameof(OrganizationId), nameof(KeyHash), IsUnique = true)]
public class RevenueCatConnection : AuditableEntity<int>
{
    /// <summary>
    /// Maximum length of <see cref="Name"/>.
    /// </summary>
    public const int NameMaxLength = 100;

    /// <summary>
    /// Maximum length of <see cref="KeyHash"/>.
    /// </summary>
    public const int KeyHashMaxLength = 64;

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
    /// Name the organization gave the key, unique in the organization.
    /// </summary>
    [Required]
    [MaxLength(NameMaxLength)]
    public string Name { get; set; }

    /// <summary>
    /// SHA-256 of the organization and the key (hex), so the same key is not saved twice. Null for a key saved before
    /// several keys were possible, until the next key is saved.
    /// </summary>
    [MaxLength(KeyHashMaxLength)]
    public string KeyHash { get; set; }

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
