using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.MarketingDtos;
using Storeasy.Application.Utils.Marketing;

namespace Storeasy.Application.Features.Marketing.GetMarketingProject;

/// <summary>
/// One project of the marketing screen in detail: its figures and days for a period, and per site the visits, Google Search
/// results, largest visit sources, searches and search landing pages, and per package the downloads. Exactly one id is
/// given; a part of a project answers with its project.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetMarketingProjectQuery : IQuery<MarketingProjectDetailDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// A project the organization put together.
    /// </summary>
    public int? ProjectId { get; set; }

    /// <summary>
    /// An app.
    /// </summary>
    public int? AppId { get; set; }

    /// <summary>
    /// A site.
    /// </summary>
    public int? SiteId { get; set; }

    /// <summary>
    /// A package group.
    /// </summary>
    public int? PackageGroupId { get; set; }

    /// <summary>
    /// A tracked package.
    /// </summary>
    public int? PackageId { get; set; }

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

    /// <summary>
    /// The row asked for; null unless exactly one id is given.
    /// </summary>
    internal MarketingKey? Key()
    {
        var given = new (MarketingPartKind? Kind, int? Id)[]
        {
            (null, ProjectId),
            (MarketingPartKind.App, AppId),
            (MarketingPartKind.Site, SiteId),
            (MarketingPartKind.PackageGroup, PackageGroupId),
            (MarketingPartKind.Package, PackageId),
        }.Where(k => k.Id.HasValue).ToList();

        return given.Count == 1 ? new MarketingKey(given[0].Kind, given[0].Id.Value) : null;
    }
}
