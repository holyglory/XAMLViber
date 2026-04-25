using Microsoft.Extensions.DependencyInjection;
using XAMLViber.Abstractions;

namespace XAMLViber.Devices.Desktop;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXAMLViberDesktopDevices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<DesktopProcessLauncher>();
        services.AddSingleton<DesktopDeviceBridge>();
        services.AddSingleton<IDeviceBridge>(sp => sp.GetRequiredService<DesktopDeviceBridge>());

        return services;
    }
}
