using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using StackExchange.Redis;
using Storeasy.Infrastructure;

namespace Storeasy.UnitTests.TestSupport;

/// <summary>
/// The infrastructure services as the application registers them (committed appsettings, no reachable database or Redis),
/// to test the registrations of the Milvasoft packages for one request.
/// </summary>
public static class InfrastructureServices
{
    /// <summary>
    /// Builds the services for <paramref name="httpContext"/>.
    /// </summary>
    /// <param name="httpContext"></param>
    /// <param name="configureServices">Replaces services, e.g. with mocks.</param>
    /// <returns></returns>
    public static ServiceProvider Create(HttpContext httpContext, Action<IServiceCollection> configureServices = null)
    {
        var configuration = new ConfigurationManager();

        configuration.AddJsonFile(Path.Combine(SourceCode.SolutionRoot, "src", "Storeasy.Api", "appsettings.json"));
        configuration.AddInMemoryCollection(new Dictionary<string, string> { ["ConnectionStrings:DefaultConnectionString"] = "Host=localhost" });

        var services = new ServiceCollection();

        // Registered first: the caching registration connects to Redis (and waits for the timeout) only when there is no multiplexer.
        services.AddSingleton(Mock.Of<IConnectionMultiplexer>());
        services.AddLogging();
        services.AddInfrastructureServices(configuration);
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor { HttpContext = httpContext });
        services.AddSingleton(FakeLocalizer.Create().Object);

        configureServices?.Invoke(services);

        return services.BuildServiceProvider();
    }
}
