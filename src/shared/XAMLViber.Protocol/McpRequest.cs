namespace XAMLViber.Protocol;

public sealed class McpRequest : McpMessage
{
    public override McpMessageKind Kind => McpMessageKind.Request;

    public required string Id { get; init; }

    public required string Method { get; init; }

    public object? Params { get; init; }
}
