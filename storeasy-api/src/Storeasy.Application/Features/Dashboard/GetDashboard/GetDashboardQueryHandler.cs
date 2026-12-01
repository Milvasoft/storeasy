using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Utils.Content;

namespace Storeasy.Application.Features.Dashboard.GetDashboard;

/// <summary>
/// Handles <see cref="GetDashboardQuery"/>: the dashboard service's figures plus the compliance deadlines of the next
/// <see cref="ComplianceDays"/> days (the compliance calendar's own list).
/// </summary>
/// <param name="DashboardService"></param>
/// <param name="ContentService"></param>
/// <param name="ReadinessService"></param>
/// <param name="RulesCatalog"></param>
/// <param name="TimeProvider"></param>
public record GetDashboardQueryHandler(IDashboardService DashboardService,
                                       IStoreContentService ContentService,
                                       IReadinessService ReadinessService,
                                       IRulesCatalog RulesCatalog,
                                       TimeProvider TimeProvider) : IInterceptable, IQueryHandler<GetDashboardQuery, DashboardDto>
{
    /// <summary>
    /// Days of compliance deadlines shown.
    /// </summary>
    public const int ComplianceDays = 30;

    private readonly IDashboardService _dashboardService = DashboardService;
    private readonly IStoreContentService _contentService = ContentService;
    private readonly IReadinessService _readinessService = ReadinessService;
    private readonly IRulesCatalog _rulesCatalog = RulesCatalog;
    private readonly TimeProvider _timeProvider = TimeProvider;

    /// <inheritdoc/>
    public async Task<Response<DashboardDto>> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
    {
        var dashboard = await _dashboardService.GetAsync(request.OrganizationId, request.From, request.To, request.Days, cancellationToken);

        if (!dashboard.IsSuccess)
            return dashboard;

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var compliance = await OrganizationCompliance.ListAsync(_contentService, _readinessService, _rulesCatalog, request.OrganizationId, today, today, today.AddDays(ComplianceDays), true, cancellationToken);
        var items = compliance.Where(c => c.DueDate.HasValue).Select(c => new AttentionItemDto
        {
            Kind = "compliance",
            Title = c.Title,
            Detail = c.AppName,
            AppId = c.AppId,
            Link = "/compliance",
            Date = c.DueDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            Severity = c.DaysLeft is <= 7 ? "danger" : "warning",
        });

        dashboard.Data.Attention = [.. dashboard.Data.Attention.Concat(items).OrderBy(i => i.Severity == "danger" ? 0 : 1).ThenBy(i => i.Kind == "compliance" ? i.Date : null).ThenByDescending(i => i.Kind == "compliance" ? null : i.Date)];

        return dashboard;
    }
}
