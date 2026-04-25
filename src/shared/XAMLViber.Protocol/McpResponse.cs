namespace XAMLViber.Protocol;

public sealed class McpResponse : McpMessage
{
    public override McpMessageKind Kind => McpMessageKind.Response;

    public required string Id { get; init; }

    public object? Result { get; init; }

    public McpError? Error { get; init; }
}

public sealed record McpError(int Code, string Message, object? Data = null);
