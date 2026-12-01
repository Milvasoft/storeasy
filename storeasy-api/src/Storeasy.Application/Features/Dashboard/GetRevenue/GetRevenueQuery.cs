using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.GetRevenue;

/// <summary>
/// The revenue of a period from the stores' sales reports (proceeds and sales in the organization's reporting currency, units, daily, by country, product type, app and store, with the change against the previous period) and RevenueCat's figures apart. Filters: app, store, country, product type.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetRevenueQuery : IQuery<RevenueReportDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// One app.
    /// </summary>
    public int? AppId { get; set; }

    /// <summary>
    /// One store.
    /// </summary>
    public StoreKind? Store { get; set; }

    /// <summary>
    /// One country (ISO 3166 alpha-2).
    /// </summary>
    public string Country { get; set; }

    /// <summary>
    /// One product type.
    /// </summary>
    public RevenueProductType? ProductType { get; set; }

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
