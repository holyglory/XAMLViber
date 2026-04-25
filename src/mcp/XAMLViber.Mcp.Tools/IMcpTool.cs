using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools;

/// <summary>
/// Shape every tool implements. Definitions are registered into the ToolRegistry at daemon startup.
/// </summary>
public interface IMcpTool
{
    static abstract ToolDefinition Definition { get; }

    Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken);
}
