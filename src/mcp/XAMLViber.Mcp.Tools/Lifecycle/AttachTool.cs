using XAMLViber.Daemon;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Lifecycle;

public sealed class AttachTool : IMcpTool
{
    private readonly SessionManager _sessionManager;

    public AttachTool(SessionManager sessionManager)
    {
        _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
    }

    public static ToolDefinition Definition => new(
        Name: "attach",
        Description: "Attach to a running session by endpoint and token.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["endpoint"] = new ToolSchema("string", Description: "Runtime endpoint URI."),
                ["token"] = new ToolSchema("string", Description: "Authentication token."),
                ["pid"] = new ToolSchema("integer", Description: "Process ID (optional, for reading token file)."),
                ["token_file"] = new ToolSchema("string", Description: "Token file path (optional).")
            }));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var endpoint = ToolArgs.GetOptionalString(call.Arguments, "endpoint");
            var token = ToolArgs.GetOptionalString(call.Arguments, "token");

            if (string.IsNullOrEmpty(endpoint))
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent("Missing required argument: endpoint") });
            }

            if (string.IsNullOrEmpty(token))
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent("Missing required argument: token") });
            }

            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent($"Invalid endpoint URI: {endpoint}") });
            }

            var session = await _sessionManager.AttachAsync(uri, token, cancellationToken).ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] {
                    new JsonToolContent(new
                    {
                        SessionId = session.Info.SessionId,
                        Device = session.Info.Device,
                        State = session.Info.State.ToString()
                    }) });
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
                Content: new ToolContent[] { new TextToolContent($"Failed to attach: {ex.Message}") });
        }
    }
}
