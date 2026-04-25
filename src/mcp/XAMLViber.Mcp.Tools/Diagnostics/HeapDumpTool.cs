using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;
using XAMLViber.Runtime.Diagnostics;

namespace XAMLViber.Mcp.Tools.Diagnostics;

public sealed class HeapDumpTool : IMcpTool
{
    private static readonly string[] RequiredFields = ["process_id"];

    public static ToolDefinition Definition => new(
        Name: "heap_dump",
        Description: "Capture a heap dump from a running process.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["process_id"] = new ToolSchema("integer", Description: "Process ID to capture heap from (required).")
            },
            Required: RequiredFields));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var processId = ToolArgs.GetRequiredInt(call.Arguments, "process_id");

            using var bridge = new EventPipeBridge(processId);
            var path = await bridge.CaptureHeapDumpAsync(cancellationToken).ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new TextToolContent($"Heap dump written to {path}") });
        }
        catch (InvalidOperationException ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Process error: {ex.Message}") });
        }
        catch (NotSupportedException ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Heap dump not supported on this platform: {ex.Message}") });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to capture heap dump: {ex.Message}") });
        }
    }
}
