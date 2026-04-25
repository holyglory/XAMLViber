using XAMLViber.Daemon;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Lifecycle;

public sealed class StopTool : IMcpTool
{
    private static readonly string[] RequiredArgs = { "key" };
    private readonly RunningProcessRegistry _processRegistry;

    public StopTool(RunningProcessRegistry processRegistry)
    {
        _processRegistry = processRegistry ?? throw new ArgumentNullException(nameof(processRegistry));
    }

    public static ToolDefinition Definition => new(
        Name: "stop",
        Description: "Stop a running process by its key.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["key"] = new ToolSchema("string", Description: "Process key returned by run.")
            },
            Required: RequiredArgs));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var key = ToolArgs.GetRequiredString(call.Arguments, "key");

            if (!_processRegistry.TryRemove(key, out var handle) || handle == null)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent($"No running process found with key: {key}") });
            }

            await handle.KillAsync().ConfigureAwait(false);
            await handle.DisposeAsync().ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new TextToolContent($"Stopped process: {key}") });
        }
        catch (ArgumentException ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Invalid argument: {ex.Message}") });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to stop process: {ex.Message}") });
        }
    }
}
