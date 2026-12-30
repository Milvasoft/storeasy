using Cronos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Milvasoft.JobScheduling;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Models;
using Storeasy.Infrastructure.Jobs;
using Storeasy.Infrastructure.Notifications;

namespace Storeasy.Infrastructure.Marketing;

/// <summary>
/// Registers the marketing screen (docs/marketing.md): the OpenPanel client, the service, the sync job and the daily
/// schedule.
/// </summary>
public static class MarketingServiceCollectionExtensions
{
    private const long _maxAnswerBytes = 20 * 1024 * 1024;

    /// <summary>
    /// Adds the marketing services.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configurationManager"></param>
    /// <returns></returns>
    public static IServiceCollection AddMarketingServices(this IServiceCollection services, IConfigurationManager configurationManager)
    {
        services.AddSingleton(configurationManager.GetSection(MarketingOptions.SectionName).Get<MarketingOptions>() ?? new MarketingOptions());

        services.AddHttpClient(OpenPanelClient.HttpClientName, client =>
                {
                    client.Timeout = TimeSpan.FromMinutes(2);
                    client.MaxResponseContentBufferSize = _maxAnswerBytes;
                })
                .ConfigurePrimaryHttpMessageHandler(provider => GuardedConnection.CreateHandler(provider.GetRequiredService<IWebhookUrlGuard>(), provider.GetRequiredService<IHostResolver>()));
        services.AddSingleton<IOpenPanelApi, OpenPanelClient>();
        services.AddScoped<IMarketingService, MarketingService>();
        services.AddScoped<IStoreJobHandler, SyncMarketingJobHandler>();

        // After the revenue reads (05:30), so the screen has yesterday's store figures too.
        services.AddMilvaCronJob<MarketingSyncJob>(c =>
        {
            c.TimeZoneInfo = TimeZoneInfo.Utc;
            c.CronExpression = "45 5 * * *";
            c.CronFormat = CronFormat.Standard;
        });

        return services;
    }
}
