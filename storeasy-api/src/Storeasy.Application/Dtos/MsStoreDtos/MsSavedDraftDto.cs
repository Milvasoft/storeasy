using Milvasoft.Attributes.Annotations;
using Storeasy.Domain.MsStore;
using System.Linq.Expressions;
using System.Text.Json.Serialization;

namespace Storeasy.Application.Dtos.MsStoreDtos;

/// <summary>
/// A Microsoft Store draft storeasy saved before deleting it, without its content.
/// </summary>
public class MsSavedDraftDto
{
    /// <summary>
    /// Saved draft id.
    /// </summary>
    public long Id { get; set; }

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
    public string FlightId { get; set; }

    /// <summary>
    /// Add-on of an add-on draft.
    /// </summary>
    public string AddonStoreId { get; set; }

    /// <summary>
    /// The deleted draft.
    /// </summary>
    public string OldSubmissionId { get; set; }

    /// <summary>
    /// The draft created in its place, once known.
    /// </summary>
    public string NewSubmissionId { get; set; }

    /// <summary>
    /// How far the re-creation got.
    /// </summary>
    public MsSavedDraftState State { get; set; }

    /// <summary>
    /// The job that creates the draft again.
    /// </summary>
    public long StoreJobId { get; set; }

    /// <summary>
    /// UTC instant the content was saved.
    /// </summary>
    public DateTime? SavedDate { get; set; }

    /// <summary>
    /// Projection from a row; the sealed content is never read here.
    /// </summary>
    [JsonIgnore]
    [ExcludeFromMetadata]
    public static Expression<Func<MsSavedDraft, MsSavedDraftDto>> Projection { get; } = d => new MsSavedDraftDto
    {
        Id = d.Id,
        StoreAppId = d.StoreAppId,
        Target = d.Target,
        FlightId = d.FlightId,
        AddonStoreId = d.AddonStoreId,
        OldSubmissionId = d.OldSubmissionId,
        NewSubmissionId = d.NewSubmissionId,
        State = d.State,
        StoreJobId = d.StoreJobId,
        SavedDate = d.CreationDate,
    };
}
