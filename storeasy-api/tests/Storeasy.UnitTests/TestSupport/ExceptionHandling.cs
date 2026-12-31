using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Milvasoft.Middlewares.ExceptionHandling;
using Storeasy.Api.AppStartup;

namespace Storeasy.UnitTests.TestSupport;

/// <summary>
/// The exception handling middleware of Milvasoft.Middlewares with the options the application registers.
/// </summary>
public static class ExceptionHandling
{
    /// <summary>
    /// Creates the middleware in front of <paramref name="next"/>.
    /// </summary>
    /// <param name="next"></param>
    /// <param name="loggerFactory"></param>
    /// <returns></returns>
    public static MilvaExceptionHandlingMiddleware Create(RequestDelegate next, ILoggerFactory loggerFactory = null)
    {
        using var serviceProvider = new ServiceCollection().AddExceptionHandling().BuildServiceProvider();

        return new(next,
                   serviceProvider.GetRequiredService<IOptions<ExceptionHandlingOptions>>(),
                   (loggerFactory ?? NullLoggerFactory.Instance).CreateLogger<MilvaExceptionHandlingMiddleware>());
    }
}
