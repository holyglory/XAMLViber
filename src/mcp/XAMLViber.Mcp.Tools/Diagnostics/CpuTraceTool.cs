using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;
using XAMLViber.Runtime.Diagnostics;

namespace XAMLViber.Mcp.Tools.Diagnostics;

public sealed class CpuTraceTool : IMcpTool
{
    private static readonly string[] RequiredFields = ["process_id"];

    public static ToolDefinition Definition => new(
        Name: "cpu_trace",
        Description: "Collect a CPU trace from a running process using EventPipe.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["process_id"] = new ToolSchema("integer", Description: "Process ID to trace (required)."),
                ["duration_seconds"] = new ToolSchema("integer", Description: "Trace duration in seconds (optional; defaults to 10).")
            },
            Required: RequiredFields));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var processId = ToolArgs.GetRequiredInt(call.Arguments, "process_id");
            var durationSeconds = ToolArgs.GetOptionalInt(call.Arguments, "duration_seconds") ?? 10;

            if (durationSeconds <= 0)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent("Duration must be greater than 0 seconds.") });
            }

            using var bridge = new EventPipeBridge(processId);
            var path = await bridge.CollectCpuTraceAsync(TimeSpan.FromSeconds(durationSeconds), cancellationToken).ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new TextToolContent($"CPU trace written to {path}") });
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
                Content: new ToolContent[] { new TextToolContent($"CPU tracing not supported on this platform: {ex.Message}") });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to collect CPU trace: {ex.Message}") });
        }
    }
}
