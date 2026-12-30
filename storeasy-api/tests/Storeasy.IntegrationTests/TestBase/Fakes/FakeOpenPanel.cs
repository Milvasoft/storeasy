using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Marketing;
using Storeasy.Domain.JsonModels;
using System.Collections.Concurrent;

namespace Storeasy.IntegrationTests.TestBase.Fakes;

/// <summary>
/// OpenPanel without OpenPanel: projects by client secret, visits, Google Search days and lists by project.
/// </summary>
public sealed class FakeOpenPanel : IOpenPanelApi
{
    /// <summary>Projects by client secret; an unknown secret answers 401.</summary>
    public ConcurrentDictionary<string, List<OpenPanelProject>> Projects { get; } = new(StringComparer.Ordinal);

    /// <summary>Visits by project id.</summary>
    public ConcurrentDictionary<string, List<OpenPanelTrafficDay>> Traffic { get; } = new(StringComparer.Ordinal);

    /// <summary>Google Search days by project id.</summary>
    public ConcurrentDictionary<string, List<OpenPanelSearchDay>> Search { get; } = new(StringComparer.Ordinal);

    /// <summary>Failures of the visits by project id, and of the project list by client secret.</summary>
    public ConcurrentDictionary<string, StoreCallException> Failures { get; } = new(StringComparer.Ordinal);

    /// <summary>Failures of the Google Search days by project id.</summary>
    public ConcurrentDictionary<string, StoreCallException> SearchFailures { get; } = new(StringComparer.Ordinal);

    /// <summary>Reads made, as "kind|project or secret|from".</summary>
    public ConcurrentQueue<string> Reads { get; } = new();

    /// <inheritdoc/>
    public Task<List<OpenPanelProject>> ListProjectsAsync(OpenPanelAccess access, CancellationToken cancellationToken)
    {
        Reads.Enqueue($"projects|{access.ClientSecret}|");

        if (Failures.TryGetValue(access.ClientSecret, out var failure))
            throw failure;

        return Projects.TryGetValue(access.ClientSecret, out var projects) ? Task.FromResult(projects) : throw new StoreCallException("OpenPanel answered 401: invalid client", 401, false);
    }

    /// <inheritdoc/>
    public Task<List<OpenPanelTrafficDay>> GetTrafficAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        Reads.Enqueue($"traffic|{projectId}|{from:yyyy-MM-dd}");

        return Failures.TryGetValue(projectId, out var failure) ? throw failure : Task.FromResult((Traffic.GetValueOrDefault(projectId) ?? []).Where(d => d.Date >= from && d.Date <= to).ToList());
    }

    /// <inheritdoc/>
    public Task<List<OpenPanelSearchDay>> GetSearchAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        Reads.Enqueue($"search|{projectId}|{from:yyyy-MM-dd}");

        return SearchFailures.TryGetValue(projectId, out var failure) ? throw failure : Task.FromResult((Search.GetValueOrDefault(projectId) ?? []).Where(d => d.Date >= from && d.Date <= to).ToList());
    }

    /// <inheritdoc/>
    public Task<List<SiteHighlight>> GetReferrersAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, int limit, CancellationToken cancellationToken)
        => Task.FromResult<List<SiteHighlight>>([new() { Name = "Google", Count = 30 }, new() { Name = null, Count = 12 }]);

    /// <inheritdoc/>
    public Task<List<SiteHighlight>> GetSearchQueriesAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, int limit, CancellationToken cancellationToken)
        => Task.FromResult<List<SiteHighlight>>([new() { Name = "mola app", Count = 9, Impressions = 80, Position = 2.4 }]);

    /// <inheritdoc/>
    public Task<List<SiteHighlight>> GetSearchPagesAsync(OpenPanelAccess access, string projectId, DateOnly from, DateOnly to, int limit, CancellationToken cancellationToken)
        => Task.FromResult<List<SiteHighlight>>([new() { Name = "https://mola.example/", Count = 9, Impressions = 80, Position = 2.4 }]);
}
