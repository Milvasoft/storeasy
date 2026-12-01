using Storeasy.Application.Dtos.ReadinessDtos;

namespace Storeasy.Application.Utils.Content;

/// <summary>
/// The rules catalog deadlines of every store record of an organization (the compliance calendar), shared by the
/// compliance list and the dashboard.
/// </summary>
public static class OrganizationCompliance
{
    /// <summary>
    /// The deadlines between <paramref name="from"/> and <paramref name="to"/>, earliest first; with
    /// <paramref name="openOnly"/> without the done ones.
    /// </summary>
    public static async Task<List<ComplianceItemDto>> ListAsync(IStoreContentService contentService,
                                                                IReadinessService readinessService,
                                                                IRulesCatalog rulesCatalog,
                                                                int organizationId,
                                                                DateOnly today,
                                                                DateOnly? from,
                                                                DateOnly? to,
                                                                bool openOnly,
                                                                CancellationToken cancellationToken)
    {
        var records = await contentService.GetStoreAppsAsync(organizationId, null, cancellationToken);
        var steps = await readinessService.GetStepsAsync(organizationId, null, cancellationToken);
        var language = System.Globalization.CultureInfo.CurrentUICulture.Name;

        return [.. records.SelectMany(r => ComplianceTimeline.Evaluate(r, contentService.Subject(r, null), rulesCatalog.Current, steps.GetValueOrDefault((r.AppId, r.Store)) ?? [], today, language))
                          .Where(i => i.DueDate != null)
                          .Where(i => from == null || i.DueDate >= from)
                          .Where(i => to == null || i.DueDate <= to)
                          .Where(i => !openOnly || i.Status != ComplianceStatus.Done)
                          .OrderBy(i => i.DueDate)
                          .ThenBy(i => i.AppName)];
    }
}
