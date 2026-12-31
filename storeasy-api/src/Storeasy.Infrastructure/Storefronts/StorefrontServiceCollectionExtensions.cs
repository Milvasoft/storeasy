using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Models;

namespace Storeasy.Infrastructure.Storefronts;

/// <summary>
/// Registers the organizations' own stores (docs/own-store.md).
/// </summary>
public static class StorefrontServiceCollectionExtensions
{
    /// <summary>
    /// Adds the own store services.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configurationManager"></param>
    /// <returns></returns>
    public static IServiceCollection AddStorefrontServices(this IServiceCollection services, IConfigurationManager configurationManager)
    {
        services.AddSingleton(configurationManager.GetSection(StorefrontOptions.SectionName).Get<StorefrontOptions>() ?? new StorefrontOptions());
        services.AddScoped<IStorefrontService, StorefrontService>();
        services.AddScoped<IStorefrontPageService, StorefrontPageService>();

        return services;
    }
}
