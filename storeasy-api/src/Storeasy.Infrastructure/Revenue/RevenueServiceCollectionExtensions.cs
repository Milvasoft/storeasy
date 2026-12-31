using Cronos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Milvasoft.JobScheduling;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Models;
using Storeasy.Infrastructure.Jobs;

namespace Storeasy.Infrastructure.Revenue;

/// <summary>
/// Registers revenue and the dashboard (docs/dashboard.md): the sales report reader, the RevenueCat client, the services,
/// the sync jobs and the daily schedule.
/// </summary>
public static class RevenueServiceCollectionExtensions
{
    /// <summary>
    /// Adds the revenue services.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configurationManager"></param>
    /// <returns></returns>
    public static IServiceCollection AddRevenueServices(this IServiceCollection services, IConfigurationManager configurationManager)
    {
        services.AddSingleton(configurationManager.GetSection(RevenueOptions.SectionName).Get<RevenueOptions>() ?? new RevenueOptions());

        services.AddHttpClient(RevenueCatClient.HttpClientName, client => client.Timeout = TimeSpan.FromMinutes(2));
        services.AddSingleton<IRevenueCatApi, RevenueCatClient>();
        services.AddScoped<IRevenueGateway, RevenueGateway>();
        services.AddScoped<ISubscriptionReportService, SubscriptionReportService>();
        services.AddScoped<ExchangeRateWriter>();
        services.AddScoped<IRevenueService, RevenueService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IStoreJobHandler, SyncRevenueJobHandler>();
        services.AddScoped<IStoreJobHandler, SyncRevenueCatJobHandler>();

        services.AddMilvaCronJob<RevenueSyncJob>(c =>
        {
            c.TimeZoneInfo = TimeZoneInfo.Utc;
            c.CronExpression = "30 5 * * *";
            c.CronFormat = CronFormat.Standard;
        });

        return services;
    }
}
