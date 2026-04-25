using XAMLViber.Daemon.DebugAdapter;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Debug;

public sealed class StepTool : IMcpTool
{
    private static readonly string[] RequiredFields = ["kind"];
    private readonly DebugSessionRegistry _sessionRegistry;

    public StepTool(DebugSessionRegistry sessionRegistry)
    {
        _sessionRegistry = sessionRegistry ?? throw new ArgumentNullException(nameof(sessionRegistry));
    }

    public static ToolDefinition Definition => new(
        Name: "step",
        Description: "Step through the debuggee (over, into, or out).",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["kind"] = new ToolSchema("string", Description: "Step kind: 'over', 'into', or 'out' (required)."),
                ["thread_id"] = new ToolSchema("number", Description: "Thread ID (optional)."),
                ["session_id"] = new ToolSchema("string", Description: "Session ID (optional; uses current session if not specified).")
            },
            Required: RequiredFields));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var kindStr = ToolArgs.GetRequiredString(call.Arguments, "kind");
            var threadId = ToolArgs.GetOptionalInt(call.Arguments, "thread_id");
            var sessionId = ToolArgs.GetOptionalString(call.Arguments, "session_id");

            if (!Enum.TryParse<StepKind>(kindStr, ignoreCase: true, out var kind))
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent($"Invalid step kind: '{kindStr}'. Must be 'over', 'into', or 'out'.") });

            DebugSession? session = null;

            if (!string.IsNullOrEmpty(sessionId))
            {
                if (!_sessionRegistry.TryGet(sessionId, out session))
                    return new ToolResult(
                        IsError: true,
                        Content: new ToolContent[] { new TextToolContent($"Session '{sessionId}' not found.") });
            }
            else
            {
                session = _sessionRegistry.Current;
            }

            if (session == null)
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent("No debug session active.") });

            await session.Engine.StepAsync(threadId, kind, cancellationToken).ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new TextToolContent($"Stepped {kind}.") });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to step: {ex.Message}") });
        }
    }
}
