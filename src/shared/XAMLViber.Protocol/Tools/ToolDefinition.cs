namespace XAMLViber.Protocol.Tools;

/// <summary>
/// MCP tool descriptor published to clients at handshake time.
/// </summary>
public sealed record ToolDefinition(
    string Name,
    string Description,
    ToolSchema InputSchema,
    ToolSchema? OutputSchema = null,
    IReadOnlyList<string>? Categories = null);

/// <summary>JSON Schema subset sufficient to describe MCP tool inputs/outputs.</summary>
public sealed record ToolSchema(
    string Type,
    IReadOnlyDictionary<string, ToolSchema>? Properties = null,
    IReadOnlyList<string>? Required = null,
    string? Description = null,
    ToolSchema? Items = null);
