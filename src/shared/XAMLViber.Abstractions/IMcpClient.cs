using XAMLViber.Protocol.Tools;

namespace XAMLViber.Abstractions;

public interface IMcpClient : IAsyncDisposable
{
    Task ConnectAsync(Uri endpoint, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ToolDefinition>> ListToolsAsync(CancellationToken cancellationToken = default);

    Task<ToolResult> CallToolAsync(ToolCall call, CancellationToken cancellationToken = default);

    IAsyncEnumerable<object> SubscribeAsync(string eventName, CancellationToken cancellationToken = default);
}
