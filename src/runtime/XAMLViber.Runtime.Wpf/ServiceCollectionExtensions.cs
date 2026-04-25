using System;
using Microsoft.Extensions.DependencyInjection;
using XAMLViber.Abstractions;

#pragma warning disable CA1510

namespace XAMLViber.Runtime.Wpf;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXAMLViberWpf(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Register platform adapters
        services.AddSingleton<IAppHost, WpfAppHost>();
        services.AddSingleton<IVisualTreeInspector, WpfVisualTreeInspector>();
        services.AddSingleton<IScreenshotProvider, WpfScreenshotProvider>();
        services.AddSingleton<IInputSimulator, WpfInputSimulator>();
        services.AddSingleton<IXamlSource, WpfXamlSource>();
        services.AddSingleton<IHotReloadClient, WpfHotReloadAdapter>();

        // Register the tool provider
        services.AddSingleton<IToolProvider, WpfToolProvider>();

        return services;
    }
}
