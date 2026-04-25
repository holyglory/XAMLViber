using XAMLViber.Daemon.DebugAdapter;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Debug;

public sealed class GetLocalsTool : IMcpTool
{
    private static readonly string[] RequiredFields = ["frame_id"];
    private readonly DebugSessionRegistry _sessionRegistry;

    public GetLocalsTool(DebugSessionRegistry sessionRegistry)
    {
        _sessionRegistry = sessionRegistry ?? throw new ArgumentNullException(nameof(sessionRegistry));
    }

    public static ToolDefinition Definition => new(
        Name: "get_locals",
        Description: "Get local variables for a stack frame.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["frame_id"] = new ToolSchema("number", Description: "Frame ID (required)."),
                ["session_id"] = new ToolSchema("string", Description: "Session ID (optional; uses current session if not specified).")
            },
            Required: RequiredFields));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var frameId = ToolArgs.GetOptionalInt(call.Arguments, "frame_id")
                ?? throw new ArgumentException("'frame_id' is required and must be a number.", nameof(call));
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

            var variables = await session.Engine.GetLocalsAsync(frameId, cancellationToken)
                .ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] {
                    new JsonToolContent(variables.Select(v => new
                    {
                        v.Name,
                        v.Value,
                        v.Type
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
                Content: new ToolContent[] { new TextToolContent($"Failed to get locals: {ex.Message}") });
        }
    }
}
