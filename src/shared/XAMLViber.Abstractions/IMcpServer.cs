using XAMLViber.Protocol.Tools;

namespace XAMLViber.Abstractions;

public interface IMcpServer : IAsyncDisposable
{
    Task StartAsync(CancellationToken cancellationToken = default);

    Task StopAsync(CancellationToken cancellationToken = default);

    IReadOnlyList<ToolDefinition> GetTools();

    Task<ToolResult> CallToolAsync(ToolCall call, CancellationToken cancellationToken = default);
}
