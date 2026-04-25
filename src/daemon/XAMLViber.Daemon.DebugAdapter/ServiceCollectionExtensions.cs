using Microsoft.Extensions.DependencyInjection;

namespace XAMLViber.Daemon.DebugAdapter;

/// <summary>
/// DI extension methods for registering debug adapter services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the DebugAdapter infrastructure: DebugEngineRegistry and DebugSessionRegistry.
    /// Also registers netcoredbg as the default engine.
    /// </summary>
    public static IServiceCollection AddXAMLViberDebugAdapter(this IServiceCollection services)
    {
        // Registry services
        services.AddSingleton<DebugEngineRegistry>(provider =>
        {
            var registry = new DebugEngineRegistry();

            // Register netcoredbg by default
            registry.Register("netcoredbg", options =>
            {
                if (options is not NetCoreDbgEngineOptions ncOptions)
                    throw new ArgumentException($"Expected NetCoreDbgEngineOptions, got {options?.GetType().Name}", nameof(options));

                return new NetCoreDbgEngine(ncOptions);
            });

            // Register vsdbg only if explicitly configured
            registry.Register("vsdbg", options =>
            {
                if (options is not VsDbgEngineOptions vsOptions)
                    throw new ArgumentException($"Expected VsDbgEngineOptions, got {options?.GetType().Name}", nameof(options));

                return new VsDbgEngine(vsOptions);
            });

            return registry;
        });

        services.AddSingleton<DebugSessionRegistry>();

        return services;
    }
}
