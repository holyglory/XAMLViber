using XAMLViber.Daemon.DebugAdapter;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Debug;

public sealed class SetBreakpointTool : IMcpTool
{
    private static readonly string[] RequiredFields = ["file", "line"];
    private readonly DebugSessionRegistry _sessionRegistry;

    public SetBreakpointTool(DebugSessionRegistry sessionRegistry)
    {
        _sessionRegistry = sessionRegistry ?? throw new ArgumentNullException(nameof(sessionRegistry));
    }

    public static ToolDefinition Definition => new(
        Name: "set_breakpoint",
        Description: "Set a breakpoint at the specified file and line. Optionally with a condition.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["file"] = new ToolSchema("string", Description: "File path (required)."),
                ["line"] = new ToolSchema("number", Description: "Line number (required, 1-indexed)."),
                ["condition"] = new ToolSchema("string", Description: "Optional condition expression."),
                ["session_id"] = new ToolSchema("string", Description: "Session ID (optional; uses current session if not specified).")
            },
            Required: RequiredFields));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var file = ToolArgs.GetRequiredString(call.Arguments, "file");
            var line = ToolArgs.GetOptionalInt(call.Arguments, "line")
                ?? throw new ArgumentException("'line' is required and must be a number.", nameof(call));
            var condition = ToolArgs.GetOptionalString(call.Arguments, "condition");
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
                    Content: new ToolContent[] { new TextToolContent("No debug session active. Call a debug command first.") });

            var result = await session.Breakpoints.SetAsync(file, line, condition, cancellationToken)
                .ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] {
                    new JsonToolContent(new
                    {
                        result.Id,
                        result.File,
                        result.Line,
                        result.Condition,
                        result.IsVerified
                    })
                });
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
                Content: new ToolContent[] { new TextToolContent($"Failed to set breakpoint: {ex.Message}") });
        }
    }
}
