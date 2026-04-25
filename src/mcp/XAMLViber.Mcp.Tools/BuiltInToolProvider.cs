using Microsoft.Extensions.DependencyInjection;
using XAMLViber.Mcp.Tools.Inspection;
using XAMLViber.Mcp.Tools.Interaction;
using XAMLViber.Runtime;

namespace XAMLViber.Mcp.Tools;

/// <summary>
/// Provides the built-in MCP tools (inspection + interaction) to the runtime.
/// Resolves each tool from DI and registers it into the ToolRegistry.
/// </summary>
public sealed class BuiltInToolProvider : IToolProvider
{
    public void RegisterTools(ToolRegistry registry, IServiceProvider services)
    {
        // Inspection tools
        var screenshotTool = services.GetRequiredService<ScreenshotTool>();
        registry.Register(ScreenshotTool.Definition, screenshotTool.ExecuteAsync);

        var getElementTool = services.GetRequiredService<GetElementTool>();
        registry.Register(GetElementTool.Definition, getElementTool.ExecuteAsync);

        var getVisualTreeTool = services.GetRequiredService<GetVisualTreeTool>();
        registry.Register(GetVisualTreeTool.Definition, getVisualTreeTool.ExecuteAsync);

        // Interaction tools
        var clickTool = services.GetRequiredService<ClickTool>();
        registry.Register(ClickTool.Definition, clickTool.ExecuteAsync);

        var typeTool = services.GetRequiredService<TypeTool>();
        registry.Register(TypeTool.Definition, typeTool.ExecuteAsync);
    }
}
