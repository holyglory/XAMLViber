using Microsoft.Extensions.DependencyInjection;

#pragma warning disable CA1510 // Use 'ArgumentNullException.ThrowIfNull' instead -- available only in net5.0+

namespace XAMLViber.Runtime;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the XAMLViber runtime services. Platform adapter packages (Runtime.Wpf, Runtime.Maui)
    /// must also be called to register their IVisualTreeInspector etc.
    /// </summary>
    public static IServiceCollection AddXAMLViberDebugServer(this IServiceCollection services, Action<XamlViberOptions>? configure = null)
    {
        if (services == null) throw new ArgumentNullException(nameof(services));

        // Register options
        services.AddSingleton<XamlViberOptions>(provider =>
        {
            var options = new XamlViberOptions();
            configure?.Invoke(options);
            return options;
        });

        // Register ToolRegistry as singleton
        services.AddSingleton<ToolRegistry>();

        // Register XamlViberRuntime as singleton
        services.AddSingleton<XamlViberRuntime>();

        return services;
    }
}
