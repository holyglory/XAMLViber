using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Interaction;

public sealed class WaitForTool : IMcpTool
{
    public static ToolDefinition Definition => throw new NotImplementedException();

    public Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken) => throw new NotImplementedException();
}
