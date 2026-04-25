using XAMLViber.Daemon.DebugAdapter;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Debug;

public sealed class ContinueTool : IMcpTool
{
    private readonly DebugSessionRegistry _sessionRegistry;

    public ContinueTool(DebugSessionRegistry sessionRegistry)
    {
        _sessionRegistry = sessionRegistry ?? throw new ArgumentNullException(nameof(sessionRegistry));
    }

    public static ToolDefinition Definition => new(
        Name: "continue",
        Description: "Continue execution of the debuggee.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["thread_id"] = new ToolSchema("number", Description: "Thread ID (optional; all threads if not specified)."),
                ["session_id"] = new ToolSchema("string", Description: "Session ID (optional; uses current session if not specified).")
            }));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var threadId = ToolArgs.GetOptionalInt(call.Arguments, "thread_id");
            var sessionId = ToolArgs.GetOptionalString(call.Arguments, "session_id");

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

            await session.Engine.ContinueAsync(threadId, cancellationToken).ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new TextToolContent("Execution continued.") });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to continue: {ex.Message}") });
        }
    }
}
