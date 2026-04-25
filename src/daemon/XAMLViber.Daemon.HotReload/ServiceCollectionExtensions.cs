using Microsoft.Extensions.DependencyInjection;

namespace XAMLViber.Daemon.HotReload;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXAMLViberHotReload(this IServiceCollection services)
    {
        services.AddSingleton<XamlReloader>();
        services.AddSingleton<CodeReloader>();
        services.AddSingleton<HotReloadEngine>();
        return services;
    }
}
