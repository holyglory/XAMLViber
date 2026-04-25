using XAMLViber.Daemon.DebugAdapter;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Debug;

public sealed class EvaluateTool : IMcpTool
{
    private static readonly string[] RequiredFields = ["expression"];
    private readonly DebugSessionRegistry _sessionRegistry;

    public EvaluateTool(DebugSessionRegistry sessionRegistry)
    {
        _sessionRegistry = sessionRegistry ?? throw new ArgumentNullException(nameof(sessionRegistry));
    }

    public static ToolDefinition Definition => new(
        Name: "evaluate",
        Description: "Evaluate an expression in the context of a stack frame.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["expression"] = new ToolSchema("string", Description: "Expression to evaluate (required)."),
                ["frame_id"] = new ToolSchema("number", Description: "Frame ID (optional)."),
                ["session_id"] = new ToolSchema("string", Description: "Session ID (optional; uses current session if not specified).")
            },
            Required: RequiredFields));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var expression = ToolArgs.GetRequiredString(call.Arguments, "expression");
            var frameId = ToolArgs.GetOptionalInt(call.Arguments, "frame_id");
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

            var result = await session.Engine.EvaluateAsync(expression, frameId, cancellationToken)
                .ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] {
                    new JsonToolContent(new
                    {
                        result.Value,
                        result.Type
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
                Content: new ToolContent[] { new TextToolContent($"Failed to evaluate: {ex.Message}") });
        }
    }
}
