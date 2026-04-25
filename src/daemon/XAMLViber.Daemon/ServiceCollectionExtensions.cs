using Microsoft.Extensions.DependencyInjection;
using XAMLViber.Daemon.BuildHost;
using XAMLViber.Daemon.DebugAdapter;
using XAMLViber.Runtime;

namespace XAMLViber.Daemon;

/// <summary>
/// DI extension methods for registering daemon services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all XAMLViber daemon core services.
    /// </summary>
    public static IServiceCollection AddXAMLViberDaemon(
        this IServiceCollection services,
        Action<DaemonOptions>? configure = null)
    {
        if (configure != null)
        {
            services.Configure(configure);
        }

        services.AddSingleton<SessionManager>();
        services.AddSingleton<ToolRegistry>();
        services.AddSingleton<DeviceRegistry>();

        // Solution and Lifecycle state
        services.AddSingleton<DaemonSolutionState>();
        services.AddSingleton<RunningProcessRegistry>();

        // Build host services (BuildRunner, SolutionLoader, DiagnosticsAggregator)
        services.AddSingleton<SolutionLoader>();
        services.AddSingleton<BuildRunner>();
        services.AddSingleton<DiagnosticsAggregator>();

        // Debug adapter services
        services.AddXAMLViberDebugAdapter();

        return services;
    }
}
