using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Models;
using System.Collections.Concurrent;

namespace Storeasy.Infrastructure.Eas;

/// <summary>
/// Keeps the EAS build usage of a project for a short time, so opening the EAS tab does not ask Expo on every render, and
/// lets the build starts of one Expo account run one after the other: a second start must see the build the first one asked
/// for. Kept in the process; storeasy runs as one API instance.
/// </summary>
/// <param name="options"></param>
/// <param name="timeProvider"></param>
public sealed class EasUsageCache(EasOptions options, TimeProvider timeProvider)
{
    private readonly EasOptions _options = options;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly ConcurrentDictionary<(int OrganizationId, string ProjectId), (ExpoBuildUsage Usage, DateTime ReadDate)> _entries = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _starts = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The usage read a short time ago, or null.
    /// </summary>
    public (ExpoBuildUsage Usage, DateTime ReadDate)? Get(int organizationId, string projectId)
        => _entries.TryGetValue((organizationId, projectId), out var entry) && entry.ReadDate.AddSeconds(_options.UsageCacheSeconds) > _timeProvider.GetUtcNow().UtcDateTime ? entry : null;

    /// <summary>
    /// Keeps a usage just read; returns when it was read.
    /// </summary>
    public DateTime Set(int organizationId, string projectId, ExpoBuildUsage usage)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        _entries[(organizationId, projectId)] = (usage, now);

        return now;
    }

    /// <summary>
    /// Waits for the other build starts of the Expo account; dispose the result when the start is saved.
    /// </summary>
    public async Task<IDisposable> EnterStartAsync(string accountName, CancellationToken cancellationToken)
    {
        var gate = _starts.GetOrAdd(accountName ?? string.Empty, _ => new SemaphoreSlim(1, 1));

        await gate.WaitAsync(cancellationToken);

        return new Start(gate);
    }

    private sealed class Start(SemaphoreSlim gate) : IDisposable
    {
        private readonly SemaphoreSlim _gate = gate;

        public void Dispose() => _gate.Release();
    }
}
