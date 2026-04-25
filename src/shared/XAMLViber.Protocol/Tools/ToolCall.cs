namespace XAMLViber.Protocol.Tools;

public sealed record ToolCall(string Name, object? Arguments);

public sealed record ToolResult(
    bool IsError,
    IReadOnlyList<ToolContent> Content);

public abstract record ToolContent(string Type);

public sealed record TextToolContent(string Text) : ToolContent("text");

public sealed record ImageToolContent(string MimeType, string Base64Data) : ToolContent("image");

public sealed record JsonToolContent(object Value) : ToolContent("json");
