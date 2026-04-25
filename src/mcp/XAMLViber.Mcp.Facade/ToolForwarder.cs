using System.Text.Json;
using XAMLViber.Daemon;
using XAMLViber.Protocol.Tools;
using XAMLViber.Runtime;

namespace XAMLViber.Mcp.Facade;

/// <summary>
/// Resolves whether a tool runs on the daemon or on a session and routes accordingly.
/// </summary>
public sealed class ToolForwarder
{
    // Tool names that are session-scoped (forward to runtime)
    private static readonly HashSet<string> SessionScopedTools = new(StringComparer.OrdinalIgnoreCase)
    {
        "screenshot",
        "get_visual_tree",
        "get_element",
        "click",
        "type",
        "send_key",
        "hover",
        "scroll",
        "long_press",
        "swipe",
        "double_click",
        "right_click"
    };

    private readonly ToolRegistry _localTools;
    private readonly SessionRouter _router;

    public ToolForwarder(ToolRegistry localTools, SessionRouter router)
    {
        _localTools = localTools ?? throw new ArgumentNullException(nameof(localTools));
        _router = router ?? throw new ArgumentNullException(nameof(router));
    }

    public IReadOnlyList<ToolDefinition> GetTools()
    {
        var localTools = _localTools.List();

        // Try to get tools from any connected session
        try
        {
            var sessions = _router.AllSessions;
            if (sessions.Count > 0)
            {
                // For v0.1, we hardcode the session tools list rather than querying.
                // In the future, we'd call: await session.Client.ListToolsAsync()
                var sessionTools = GetHardcodedSessionTools();
                return localTools.Concat(sessionTools).ToList();
            }
        }
        catch { }

        return localTools;
    }

    public async Task<ToolResult> ForwardAsync(ToolCall call, CancellationToken cancellationToken = default)
    {
        var toolName = call.Name;

        // Check if this is a session-scoped tool
        if (SessionScopedTools.Contains(toolName))
        {
            try
            {
                // Extract sessionId from arguments if present, otherwise use router to resolve
                string? sessionId = null;
                if (call.Arguments is not null)
                {
                    // Try to extract sessionId from the arguments JSON object
                    sessionId = ExtractSessionId(call.Arguments);
                }

                var session = (Session)_router.Resolve(sessionId);

                // Forward to the session's MCP client
                var result = await session.Client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);
                return result;
            }
            catch (InvalidOperationException ex)
            {
                // No active session
                return new ToolResult(
                    IsError: true,
                    Content: new[] { new TextToolContent($"No active session. Start one with `sessions/attach`. Details: {ex.Message}") });
            }
            catch (KeyNotFoundException ex)
            {
                // Session not found
                return new ToolResult(
                    IsError: true,
                    Content: new[] { new TextToolContent($"Session not found. Details: {ex.Message}") });
            }
            catch (Exception ex)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new[] { new TextToolContent($"Error calling session tool: {ex.Message}") });
            }
        }

        // Local tool — dispatch to daemon's tool registry
        return await _localTools.DispatchAsync(call, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Hardcoded list of session-scoped tool definitions for v0.1.
    /// Future versions can dynamically query from a connected session.
    /// </summary>
    private static List<ToolDefinition> GetHardcodedSessionTools()
    {
        var emptySchema = new ToolSchema("object");
        return new()
        {
            new ToolDefinition("screenshot", "Take a screenshot of the running application", emptySchema),
            new ToolDefinition("get_visual_tree", "Get the visual tree of the application", emptySchema),
            new ToolDefinition("get_element", "Get a specific element from the visual tree", emptySchema),
            new ToolDefinition("click", "Click on an element in the application", emptySchema),
            new ToolDefinition("type", "Type text into the application", emptySchema),
            new ToolDefinition("send_key", "Send a key press to the application", emptySchema),
            new ToolDefinition("hover", "Hover over an element", emptySchema),
            new ToolDefinition("scroll", "Scroll in the application", emptySchema)
        };
    }

    private static string? ExtractSessionId(object? arguments)
    {
        if (arguments is JsonElement jsonElement)
        {
            if (jsonElement.ValueKind == JsonValueKind.Object &&
                jsonElement.TryGetProperty("sessionId", out var sessionIdElement))
            {
                return sessionIdElement.GetString();
            }
        }

        return null;
    }
}
