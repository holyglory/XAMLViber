using XAMLViber.Runtime;

namespace XAMLViber.Runtime.Wpf;

/// <summary>
/// Provides the WPF platform as an IToolProvider.
/// The actual MCP tools are registered by BuiltInToolProvider from XAMLViber.Mcp.Tools.
/// This class exists to establish the dependency and ensure WPF adapters are available.
/// </summary>
public sealed class WpfToolProvider : IToolProvider
{
    public void RegisterTools(ToolRegistry registry, IServiceProvider services)
    {
        // The actual tools are registered by BuiltInToolProvider.
        // This provider ensures that WPF adapters are available for tool handlers.
    }
}
