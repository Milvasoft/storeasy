using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.StoreMetricDtos;

namespace Storeasy.Application.Features.StoreMetrics.GetDownloadTotals;

/// <summary>
/// First time downloads over all time: every app of the organization together, and app by app and store by store. The
/// stores' own history is included where the store gives it (App Store yearly and monthly sales reports, the monthly Google
/// Play files, Microsoft Store acquisitions); <c>Complete</c> and <c>Since</c> say how far back a count goes.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetDownloadTotalsQuery : IQuery<DownloadTotalsDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Only this app; null for every app.
    /// </summary>
    public int? AppId { get; set; }
}
