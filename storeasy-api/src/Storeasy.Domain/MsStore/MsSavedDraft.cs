using Microsoft.EntityFrameworkCore;
using Milvasoft.Core.EntityBases.Concrete.Auditing;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Storeasy.Domain.MsStore;

/// <summary>
/// Content of a Microsoft Store draft, saved before storeasy deletes the draft to create it again. It lets a retried job
/// continue after a crash at any step (<see cref="State"/>) and stays readable for the members when the job gives up. The
/// content is sealed, because certification notes may hold test accounts.
/// </summary>
[Table(TableNames.MsSavedDrafts)]
[Index(nameof(StoreJobId), IsUnique = true)]
[Index(nameof(StoreAppId), nameof(State))]
[Index(nameof(OrganizationId))]
public class MsSavedDraft : AuditableEntity<long>
{
    /// <summary>
    /// Owning organization.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Store record.
    /// </summary>
    public int StoreAppId { get; set; }

    /// <summary>
    /// What the draft belongs to.
    /// </summary>
    public MsSubmissionTarget Target { get; set; }

    /// <summary>
    /// Package flight of a flight draft.
    /// </summary>
    [MaxLength(MsProduct.IdMaxLength)]
    public string FlightId { get; set; }

    /// <summary>
    /// Store id of the add-on of an add-on draft.
    /// </summary>
    [MaxLength(MsProduct.IdMaxLength)]
    public string AddonStoreId { get; set; }

    /// <summary>
    /// The draft that was deleted; null when the content came from an earlier saved draft and no draft was pending.
    /// </summary>
    [MaxLength(MsProduct.IdMaxLength)]
    public string OldSubmissionId { get; set; }

    /// <summary>
    /// The draft created in its place, once known.
    /// </summary>
    [MaxLength(MsProduct.IdMaxLength)]
    public string NewSubmissionId { get; set; }

    /// <summary>
    /// The job that creates the draft again.
    /// </summary>
    public long StoreJobId { get; set; }

    /// <summary>
    /// How far that job got.
    /// </summary>
    public MsSavedDraftState State { get; set; } = MsSavedDraftState.Saved;

    /// <summary>
    /// The saved content, sealed.
    /// </summary>
    public byte[] EncryptedContent { get; set; }

    /// <summary>
    /// Data key of <see cref="EncryptedContent"/>, sealed with the master key.
    /// </summary>
    public byte[] EncryptedDataKey { get; set; }

    /// <summary>
    /// Master key version.
    /// </summary>
    public int KeyVersion { get; set; }

    /// <summary>
    /// Navigation property of the store record.
    /// </summary>
    [ForeignKey(nameof(StoreAppId))]
    public virtual StoreApp StoreApp { get; set; }
}
