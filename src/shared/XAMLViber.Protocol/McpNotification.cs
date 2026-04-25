namespace XAMLViber.Protocol;

public sealed class McpNotification : McpMessage
{
    public override McpMessageKind Kind => McpMessageKind.Notification;

    public required string Method { get; init; }

    public object? Params { get; init; }
}
