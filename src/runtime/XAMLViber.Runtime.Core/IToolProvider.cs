namespace XAMLViber.Runtime;

/// <summary>
/// Extension point for platform adapters to register their tools into the runtime.
/// Implemented by Runtime.Wpf, Runtime.Maui, etc.
/// </summary>
public interface IToolProvider
{
    /// <summary>
    /// Called during XamlViberRuntime.StartAsync to register tools.
    /// </summary>
    void RegisterTools(ToolRegistry registry, IServiceProvider services);
}
