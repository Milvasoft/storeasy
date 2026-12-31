using Microsoft.Extensions.DependencyInjection;
using Milvasoft.Components.CQRS.Validation;
using Milvasoft.Interception.Interceptors.Response;
using Storeasy.Application.Behaviours;
using System.Reflection;

namespace Storeasy.Application;

/// <summary>
/// Infrastructure service collection extensions.
/// </summary>
public static class ApplicationServiceCollectionExtensions
{
    /// <summary>
    /// Adds infrastructure services.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="assemblies"></param>
    /// <returns></returns>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, Assembly[] assemblies)
    {
        services.AddMediator(assemblies);

        return services;
    }

    /// <summary>
    /// Adds mediatR services.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="assemblies"></param>
    /// <returns></returns>
    private static IServiceCollection AddMediator(this IServiceCollection services, Assembly[] assemblies)
    {
        services.AddMediatR(opt =>
        {
            opt.RegisterServicesFromAssemblies(assemblies);
            opt.AddOpenBehavior(typeof(OrganizationAccessBehavior<,>));
            opt.AddOpenBehavior(typeof(VerifiedEmailBehavior<,>));
        });

        // Registers the validators and the behavior that answers a failed validation with the 400 envelope. After MediatR: a caller without
        // access to the organization is refused before the request is validated.
        services.AddMilvaValidation(ApplicationAssembly.Assembly);
        services.Configure<ValidationBehaviorOptions>(opt =>
        {
            opt.LeaveMessageKeysEmpty = true;
            opt.MetadataGenerator = (serviceProvider, response) => new ResponseMetadataGenerator(serviceProvider).GenerateMetadataAsync(response);
        });

        return services;
    }
}
