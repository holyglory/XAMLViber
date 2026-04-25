using XAMLViber.Daemon;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Lifecycle;

public sealed class ListDevicesTool : IMcpTool
{
    private readonly DeviceRegistry _deviceRegistry;

    public ListDevicesTool(DeviceRegistry deviceRegistry)
    {
        _deviceRegistry = deviceRegistry ?? throw new ArgumentNullException(nameof(deviceRegistry));
    }

    public static ToolDefinition Definition => new(
        Name: "list_devices",
        Description: "List all available devices (local and remote).",
        InputSchema: new ToolSchema(Type: "object"));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var devices = await _deviceRegistry.ListAllAsync(cancellationToken).ConfigureAwait(false);

            var result = devices.Select(d => new
            {
                d.Id,
                d.DisplayName,
                d.Kind,
                d.Platform,
                d.OsVersion,
                d.IsEmulator,
                d.IsConnected
            }).ToList();

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new JsonToolContent(result) });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to list devices: {ex.Message}") });
        }
    }
}
