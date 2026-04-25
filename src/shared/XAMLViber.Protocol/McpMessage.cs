namespace XAMLViber.Protocol;

/// <summary>
/// Base envelope for all MCP messages on the wire. Either a request, response, or notification.
/// </summary>
public abstract class McpMessage
{
    public string JsonRpc { get; init; } = "2.0";

    public abstract McpMessageKind Kind { get; }
}

public enum McpMessageKind
{
    Request,
    Response,
    Notification,
}
