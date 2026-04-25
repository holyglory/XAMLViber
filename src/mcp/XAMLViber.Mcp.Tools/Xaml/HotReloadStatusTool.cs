using XAMLViber.Daemon.HotReload;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Xaml;

public sealed class HotReloadStatusTool : IMcpTool
{
    private readonly HotReloadEngine _hotReloadEngine;

    public HotReloadStatusTool(HotReloadEngine hotReloadEngine)
    {
        _hotReloadEngine = hotReloadEngine ?? throw new ArgumentNullException(nameof(hotReloadEngine));
    }

    public static ToolDefinition Definition => new(
        Name: "hot_reload_status",
        Description: "Get the current hot reload status for all attached sessions.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>(),
            Required: Array.Empty<string>()));

    public Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var status = _hotReloadEngine.GetStatus();

            return Task.FromResult(new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new JsonToolContent(status) }));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to get hot reload status: {ex.Message}") }));
        }
    }
}
