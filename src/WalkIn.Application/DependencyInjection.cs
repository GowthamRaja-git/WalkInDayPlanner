using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WalkIn.Application.Abstractions.Behaviors;
using WalkIn.Application.Abstractions.Messaging;
using WalkIn.Application.Options;

namespace WalkIn.Application;

/// <summary>
/// Each layer registers its own services in one extension method, so Program.cs
/// stays short and each layer owns its wiring (dependency injection).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SearchDefaultsOptions>(configuration.GetSection(SearchDefaultsOptions.SectionName));
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ISender, Sender>();
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        AddRequestHandlers(services);

        return services;
    }

    /// <summary>Registers every IRequestHandler&lt;,&gt; in this assembly, so a new use case needs no wiring.</summary>
    private static void AddRequestHandlers(IServiceCollection services)
    {
        var handlers =
            from type in typeof(DependencyInjection).Assembly.GetTypes()
            where type is { IsClass: true, IsAbstract: false }
            from contract in type.GetInterfaces()
            where contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)
            select (contract, type);

        foreach (var (contract, implementation) in handlers)
        {
            services.AddScoped(contract, implementation);
        }
    }
}
