using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace XAMLViber.Daemon.BuildHost;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXAMLViberBuildHost(this IServiceCollection services)
    {
        services.TryAddSingleton<SolutionLoader>();
        services.TryAddSingleton<BuildRunner>();
        services.TryAddSingleton<DiagnosticsAggregator>();
        return services;
    }
}
