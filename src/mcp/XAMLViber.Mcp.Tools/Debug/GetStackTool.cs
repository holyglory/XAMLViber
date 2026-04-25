using XAMLViber.Daemon.DebugAdapter;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Debug;

public sealed class GetStackTool : IMcpTool
{
    private static readonly string[] RequiredFields = ["thread_id"];
    private readonly DebugSessionRegistry _sessionRegistry;

    public GetStackTool(DebugSessionRegistry sessionRegistry)
    {
        _sessionRegistry = sessionRegistry ?? throw new ArgumentNullException(nameof(sessionRegistry));
    }

    public static ToolDefinition Definition => new(
        Name: "get_stack",
        Description: "Get the call stack for a thread.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["thread_id"] = new ToolSchema("number", Description: "Thread ID (required)."),
                ["session_id"] = new ToolSchema("string", Description: "Session ID (optional; uses current session if not specified).")
            },
            Required: RequiredFields));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var threadId = ToolArgs.GetOptionalInt(call.Arguments, "thread_id")
                ?? throw new ArgumentException("'thread_id' is required and must be a number.", nameof(call));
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

            var frames = await session.Engine.GetStackAsync(threadId, cancellationToken)
                .ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] {
                    new JsonToolContent(frames.Select(f => new
                    {
                        f.Id,
                        f.Name,
                        f.File,
                        f.Line,
                        f.Column
                    }).ToList())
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
                Content: new ToolContent[] { new TextToolContent($"Failed to get stack: {ex.Message}") });
        }
    }
}
