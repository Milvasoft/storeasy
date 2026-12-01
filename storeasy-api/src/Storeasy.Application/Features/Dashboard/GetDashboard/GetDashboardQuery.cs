using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.GetDashboard;

/// <summary>
/// The organization dashboard of a period (7, 30, 90 days or custom, compared with the previous period of the same length):
/// revenue from the store sales reports, units, downloads, page views, conversion, rating and new reviews, RevenueCat
/// apart, daily revenue and downloads, one row per app (version states, open rejections, last release) and what needs
/// attention (rejections, plans waiting for approval, credentials, compliance deadlines, failed jobs, package alerts, EAS
/// builds).
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetDashboardQuery : IQuery<DashboardDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// First day.
    /// </summary>
    public DateOnly? From { get; set; }

    /// <summary>
    /// Last day.
    /// </summary>
    public DateOnly? To { get; set; }

    /// <summary>
    /// Last days ending yesterday, when no dates are given (default 30).
    /// </summary>
    public int? Days { get; set; }
}
