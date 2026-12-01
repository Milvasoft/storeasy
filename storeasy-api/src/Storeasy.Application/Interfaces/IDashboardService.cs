using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Interfaces;

/// <summary>
/// The organization dashboard: revenue, store page metrics, reviews and RevenueCat per period and app, and what needs
/// attention.
/// </summary>
public interface IDashboardService
{
    /// <summary>The dashboard of a period (compliance deadlines are added by the caller).</summary>
    Task<Response<DashboardDto>> GetAsync(int organizationId, DateOnly? from, DateOnly? to, int? days, CancellationToken cancellationToken);
}
