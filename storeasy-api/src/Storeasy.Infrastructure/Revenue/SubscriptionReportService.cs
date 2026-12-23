using Microsoft.EntityFrameworkCore;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Revenue;
using Storeasy.Domain.Analytics;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Stores;

namespace Storeasy.Infrastructure.Revenue;

/// <summary>
/// <see cref="ISubscriptionReportService"/>. Apple answers 404 for a day without a report, which is also all an account
/// without subscriptions ever gets: until a report exists only the last <see cref="RevenueRules.SubscriptionProbeDays"/> days
/// are asked for, then the backfill is read once and later runs repeat the last <see cref="RevenueRules.AppleRefreshDays"/>
/// days, like the sales report. Read days are replaced as a whole.
/// </summary>
/// <param name="dayRepository"></param>
/// <param name="eventRepository"></param>
/// <param name="gateway"></param>
/// <param name="timeProvider"></param>
public sealed class SubscriptionReportService(IStoreasyRepositoryBase<RevenueSubscriptionDay> dayRepository,
                                              IStoreasyRepositoryBase<RevenueSubscriptionEvent> eventRepository,
                                              IRevenueGateway gateway,
                                              TimeProvider timeProvider) : ISubscriptionReportService
{
    private readonly IStoreasyRepositoryBase<RevenueSubscriptionDay> _dayRepository = dayRepository;
    private readonly IStoreasyRepositoryBase<RevenueSubscriptionEvent> _eventRepository = eventRepository;
    private readonly IRevenueGateway _gateway = gateway;
    private readonly TimeProvider _timeProvider = timeProvider;

    /// <inheritdoc/>
    public async Task SyncAsync(IStoreJobContext context, StoreConnection connection, string secretJson, RevenueFeed feed, IReadOnlyCollection<StoreApp> records, CancellationToken cancellationToken)
    {
        var step = await context.BeginStepAsync("revenue.apple.subscriptions", StepDirection.Inbound, connection.Name, cancellationToken: cancellationToken);

        try
        {
            var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
            var to = today.AddDays(-1);
            var known = feed.SubscriptionLatestDate.HasValue && feed.SubscriptionReadDate.HasValue;
            var from = known ? RevenueRules.SubscriptionFrom(today, feed.SubscriptionReadDate.Value) : to.AddDays(1 - RevenueRules.SubscriptionProbeDays);
            var states = await ReadStatesAsync(connection, secretJson, from, to, cancellationToken);

            if (!known && states.Count > 0)
            {
                var first = today.AddDays(-RevenueRules.AppleBackfillDays);

                states.AddRange(await ReadStatesAsync(connection, secretJson, first, from.AddDays(-1), cancellationToken));
                from = first;
            }

            // Events need a subscription, so an account without any is not asked for them.
            var events = states.Count == 0 && !known ? [] : await ReadEventsAsync(connection, secretJson, from, to, cancellationToken);
            var byExternalId = records.Where(r => r.ExternalId != null).GroupBy(r => r.ExternalId, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

            if (known || states.Count > 0)
                await SaveAsync(connection.Id, from, to, States(context.OrganizationId, connection.Id, states, byExternalId), Events(context.OrganizationId, connection.Id, events, byExternalId), cancellationToken);

            if (states.Count > 0)
                feed.SubscriptionLatestDate = states.Max(s => s.Day);

            feed.SubscriptionReadDate = to;
            feed.SubscriptionError = null;
            await context.EndStepAsync(step, StoreJobStepStatus.Succeeded, states.Count == 0 ? "No subscription reports." : $"{states.Count} days, {events.Count} days with events.", cancellationToken);
        }
        catch (Exception ex) when (ex is StoreCallException or FormatException)
        {
            var message = ex is FormatException ? $"A subscription report could not be read: {ex.Message}" : ex.Message;

            feed.SubscriptionError = message.Length <= RevenueFeed.ErrorMaxLength ? message : message[..RevenueFeed.ErrorMaxLength];
            await context.EndStepAsync(step, StoreJobStepStatus.Failed, feed.SubscriptionError, cancellationToken);
        }
    }

    /// <inheritdoc/>
    public async Task<(SubscriptionFiguresDto Total, Dictionary<int, SubscriptionFiguresDto> ByApp)> GetFiguresAsync(int organizationId, int? appId, DateOnly from, DateOnly to, string currency, ExchangeRates rates, CancellationToken cancellationToken)
    {
        var beforeFrom = from.AddDays(-SubscriptionFigures.LookBackDays);
        var nowFrom = to.AddDays(-SubscriptionFigures.LookBackDays);

        // Every app's rows: the latest report day belongs to the connection, so an app missing on it has none left.
        var days = await _dayRepository.GetAllAsync(d => d.OrganizationId == organizationId && ((d.Date >= beforeFrom && d.Date < from) || (d.Date >= nowFrom && d.Date <= to)),
                                                    projection: d => new RevenueSubscriptionDay
                                                    {
                                                        StoreConnectionId = d.StoreConnectionId,
                                                        AppId = d.AppId,
                                                        AppExternalId = d.AppExternalId,
                                                        SubscriptionId = d.SubscriptionId,
                                                        SubscriptionName = d.SubscriptionName,
                                                        Date = d.Date,
                                                        Duration = d.Duration,
                                                        CustomerCurrency = d.CustomerCurrency,
                                                        ProceedsCurrency = d.ProceedsCurrency,
                                                        ActiveSubscriptions = d.ActiveSubscriptions,
                                                        ActiveTrials = d.ActiveTrials,
                                                        PaidOffers = d.PaidOffers,
                                                        MarketingOptIns = d.MarketingOptIns,
                                                        BillingRetry = d.BillingRetry,
                                                        GracePeriod = d.GracePeriod,
                                                        PricedSubscriptions = d.PricedSubscriptions,
                                                        MonthlyProceeds = d.MonthlyProceeds,
                                                        MonthlySales = d.MonthlySales,
                                                    },
                                                    cancellationToken: cancellationToken);
        var events = await _eventRepository.GetAllAsync(e => e.OrganizationId == organizationId && e.Date >= from && e.Date <= to && (appId == null || e.AppId == appId),
                                                        projection: e => new RevenueSubscriptionEvent { AppId = e.AppId, Event = e.Event, OfferType = e.OfferType, Paid = e.Paid, Quantity = e.Quantity },
                                                        cancellationToken: cancellationToken);

        return SubscriptionFigures.Build([.. days], [.. events], appId, rates, currency, from, to);
    }

    private async Task<List<(DateOnly Day, List<SubscriptionLine> Lines)>> ReadStatesAsync(StoreConnection connection, string secretJson, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var days = new List<(DateOnly, List<SubscriptionLine>)>();

        for (var day = from; day <= to; day = day.AddDays(1))
        {
            if (await _gateway.ReadAppleSubscriptionsAsync(secretJson, connection.VendorNumber, day, cancellationToken) is string text && SubscriptionReports.ParseSubscriptions(text) is { Count: > 0 } lines)
                days.Add((day, lines));
        }

        return days;
    }

    private async Task<List<(DateOnly Day, List<SubscriptionEventLine> Lines)>> ReadEventsAsync(StoreConnection connection, string secretJson, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var days = new List<(DateOnly, List<SubscriptionEventLine>)>();

        for (var day = from; day <= to; day = day.AddDays(1))
        {
            if (await _gateway.ReadAppleSubscriptionEventsAsync(secretJson, connection.VendorNumber, day, cancellationToken) is string text && SubscriptionReports.ParseEvents(text) is { Count: > 0 } lines)
                days.Add((day, lines));
        }

        return days;
    }

    private static List<RevenueSubscriptionDay> States(int organizationId, int connectionId, List<(DateOnly Day, List<SubscriptionLine> Lines)> states, Dictionary<string, StoreApp> records)
        => [.. states.SelectMany(s => s.Lines.Select(l =>
        {
            var record = records.GetValueOrDefault(l.AppExternalId);

            return new RevenueSubscriptionDay
            {
                OrganizationId = organizationId,
                StoreConnectionId = connectionId,
                AppId = record?.AppId,
                StoreAppId = record?.Id,
                AppExternalId = Trim(l.AppExternalId, RevenueDay.SkuMaxLength),
                SubscriptionId = Trim(l.SubscriptionId, RevenueDay.SkuMaxLength),
                SubscriptionName = Trim(l.SubscriptionName, RevenueDay.SkuMaxLength),
                Date = s.Day,
                Duration = Trim(l.Duration, RevenueSubscriptionDay.DurationMaxLength),
                CustomerCurrency = l.CustomerCurrency,
                ProceedsCurrency = l.ProceedsCurrency,
                ActiveSubscriptions = l.Active,
                ActiveTrials = l.Trials,
                PaidOffers = l.PaidOffers,
                MarketingOptIns = l.MarketingOptIns,
                BillingRetry = l.BillingRetry,
                GracePeriod = l.GracePeriod,
                PricedSubscriptions = l.Priced,
                MonthlyProceeds = l.MonthlyProceeds,
                MonthlySales = l.MonthlySales,
            };
        }))];

    private static List<RevenueSubscriptionEvent> Events(int organizationId, int connectionId, List<(DateOnly Day, List<SubscriptionEventLine> Lines)> events, Dictionary<string, StoreApp> records)
        => [.. events.SelectMany(e => e.Lines.Select(l =>
        {
            var record = records.GetValueOrDefault(l.AppExternalId);

            return new RevenueSubscriptionEvent
            {
                OrganizationId = organizationId,
                StoreConnectionId = connectionId,
                AppId = record?.AppId,
                StoreAppId = record?.Id,
                AppExternalId = Trim(l.AppExternalId, RevenueDay.SkuMaxLength),
                SubscriptionId = Trim(l.SubscriptionId, RevenueDay.SkuMaxLength),
                SubscriptionName = Trim(l.SubscriptionName, RevenueDay.SkuMaxLength),
                Date = e.Day,
                Event = Trim(l.Event, RevenueSubscriptionEvent.EventMaxLength),
                OfferType = Trim(l.OfferType, RevenueSubscriptionEvent.OfferTypeMaxLength),
                Paid = l.Paid,
                Quantity = l.Quantity,
            };
        }))];

    private async Task SaveAsync(int connectionId, DateOnly from, DateOnly to, List<RevenueSubscriptionDay> days, List<RevenueSubscriptionEvent> events, CancellationToken cancellationToken)
    {
        await _dayRepository.ExecuteDeleteAsync(d => d.StoreConnectionId == connectionId && d.Date >= from && d.Date <= to, cancellationToken: cancellationToken);
        await _eventRepository.ExecuteDeleteAsync(e => e.StoreConnectionId == connectionId && e.Date >= from && e.Date <= to, cancellationToken: cancellationToken);

        try
        {
            await _dayRepository.AddRangeAsync(days, cancellationToken);
            await _eventRepository.AddRangeAsync(events, cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another read of the same days saved them first (unique key); the retry replaces them.
            throw new StoreJobException("Another revenue read saved these subscription days at the same time; trying again.", transient: true);
        }
    }

    private static string Trim(string value, int max) => value == null || value.Length <= max ? value : value[..max];
}
