using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Revenue;
using System.Collections.Concurrent;

namespace Storeasy.IntegrationTests.TestBase.Fakes;

/// <summary>
/// The sales report reads without a store: App Store daily sales, subscription and event reports by vendor number and day, Play bucket files by
/// bucket and object name, and the ECB rates. Records every read; never calls anything.
/// </summary>
public sealed class FakeRevenueGateway : IRevenueGateway
{
    /// <summary>App Store reports by "vendor|yyyy-MM-dd", "vendor|yyyy-MM" and "vendor|yyyy".</summary>
    public ConcurrentDictionary<string, string> AppleReports { get; } = new(StringComparer.Ordinal);

    /// <summary>App Store subscription reports by "vendor|yyyy-MM-dd".</summary>
    public ConcurrentDictionary<string, string> AppleSubscriptions { get; } = new(StringComparer.Ordinal);

    /// <summary>App Store subscription event reports by "vendor|yyyy-MM-dd".</summary>
    public ConcurrentDictionary<string, string> AppleSubscriptionEvents { get; } = new(StringComparer.Ordinal);

    /// <summary>Failures of the subscription reports only, by vendor number.</summary>
    public ConcurrentDictionary<string, StoreCallException> SubscriptionFailures { get; } = new(StringComparer.Ordinal);

    /// <summary>Failures of the yearly and monthly sales reports only, by vendor number.</summary>
    public ConcurrentDictionary<string, StoreCallException> PeriodFailures { get; } = new(StringComparer.Ordinal);

    /// <summary>Play files by "bucket|object".</summary>
    public ConcurrentDictionary<string, byte[]> PlayFiles { get; } = new(StringComparer.Ordinal);

    /// <summary>Failures by vendor number or bucket.</summary>
    public ConcurrentDictionary<string, StoreCallException> Failures { get; } = new(StringComparer.Ordinal);

    /// <summary>The ECB XML answered.</summary>
    public string EuroRates { get; set; }

    /// <summary>Reads made.</summary>
    public ConcurrentQueue<string> Reads { get; } = new();

    /// <inheritdoc/>
    public Task<string> ReadAppleSalesAsync(string secretJson, string vendorNumber, DateOnly day, CancellationToken cancellationToken)
    {
        Reads.Enqueue($"apple|{vendorNumber}|{day:yyyy-MM-dd}");

        if (Failures.TryGetValue(vendorNumber, out var failure))
            throw failure;

        return Task.FromResult(AppleReports.GetValueOrDefault($"{vendorNumber}|{day:yyyy-MM-dd}"));
    }

    /// <inheritdoc/>
    public Task<string> ReadAppleSalesPeriodAsync(string secretJson, string vendorNumber, int year, int? month, CancellationToken cancellationToken)
    {
        var period = month is int m ? $"{year:0000}-{m:00}" : $"{year:0000}";

        Reads.Enqueue($"apple-period|{vendorNumber}|{period}");

        if (PeriodFailures.TryGetValue(vendorNumber, out var failure))
            throw failure;

        return Task.FromResult(AppleReports.GetValueOrDefault($"{vendorNumber}|{period}"));
    }

    /// <inheritdoc/>
    public Task<string> ReadAppleSubscriptionsAsync(string secretJson, string vendorNumber, DateOnly day, CancellationToken cancellationToken)
    {
        Reads.Enqueue($"subscription|{vendorNumber}|{day:yyyy-MM-dd}");

        if (SubscriptionFailures.TryGetValue(vendorNumber, out var failure))
            throw failure;

        return Task.FromResult(AppleSubscriptions.GetValueOrDefault($"{vendorNumber}|{day:yyyy-MM-dd}"));
    }

    /// <inheritdoc/>
    public Task<string> ReadAppleSubscriptionEventsAsync(string secretJson, string vendorNumber, DateOnly day, CancellationToken cancellationToken)
    {
        Reads.Enqueue($"subscription-event|{vendorNumber}|{day:yyyy-MM-dd}");

        return Task.FromResult(AppleSubscriptionEvents.GetValueOrDefault($"{vendorNumber}|{day:yyyy-MM-dd}"));
    }

    /// <inheritdoc/>
    public Task<byte[]> ReadPlayFileAsync(string secretJson, string bucket, string objectName, CancellationToken cancellationToken)
    {
        Reads.Enqueue($"play|{bucket}|{objectName}");

        if (Failures.TryGetValue(bucket, out var failure))
            throw failure;

        return Task.FromResult(PlayFiles.GetValueOrDefault($"{bucket}|{objectName}"));
    }

    /// <inheritdoc/>
    public Task<string> ReadEuroRatesAsync(CancellationToken cancellationToken) => Task.FromResult(EuroRates);
}

/// <summary>
/// RevenueCat without RevenueCat: projects, overview metrics and daily revenue by key and project.
/// </summary>
public sealed class FakeRevenueCat : IRevenueCatApi
{
    /// <summary>Projects by key; an unknown key answers 401.</summary>
    public ConcurrentDictionary<string, List<RevenueCatProject>> Projects { get; } = new(StringComparer.Ordinal);

    /// <summary>Overview by project id.</summary>
    public ConcurrentDictionary<string, RevenueCatOverview> Overviews { get; } = new(StringComparer.Ordinal);

    /// <summary>Daily revenue by project id.</summary>
    public ConcurrentDictionary<string, Dictionary<DateOnly, decimal>> Daily { get; } = new(StringComparer.Ordinal);

    /// <summary>Keys RevenueCat stopped accepting.</summary>
    public ConcurrentDictionary<string, StoreCallException> Failures { get; } = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public Task<List<RevenueCatProject>> ListProjectsAsync(string key, CancellationToken cancellationToken)
        => Failures.TryGetValue(key, out var failure) ? throw failure : Projects.TryGetValue(key, out var projects) ? Task.FromResult(projects) : throw new StoreCallException("RevenueCat answered 401: invalid key", 401, false);

    /// <inheritdoc/>
    public Task<RevenueCatOverview> GetOverviewAsync(string key, string projectId, string currency, CancellationToken cancellationToken)
        => Failures.TryGetValue(key, out var failure) ? throw failure : Task.FromResult(Overviews.GetValueOrDefault(projectId) ?? new RevenueCatOverview(currency, []));

    /// <inheritdoc/>
    public Task<Dictionary<DateOnly, decimal>> GetDailyRevenueAsync(string key, string projectId, string currency, DateOnly from, DateOnly to, CancellationToken cancellationToken)
        => Task.FromResult((Daily.GetValueOrDefault(projectId) ?? []).Where(d => d.Key >= from && d.Key <= to).ToDictionary(d => d.Key, d => d.Value));
}
