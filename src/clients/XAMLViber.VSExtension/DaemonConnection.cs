using XAMLViber.Protocol;
using XAMLViber.Protocol.Tools;
using XAMLViber.Transport.Mcp;

namespace XAMLViber.VSExtension;

/// <summary>
/// Thin wrapper around WebSocket transport + MCP client.
/// Connects to the XAMLViber daemon facade and forwards tool calls.
/// </summary>
public sealed class DaemonConnection : IAsyncDisposable
{
    private readonly Uri _endpoint;
    private readonly string _token;
    private McpClient? _mcpClient;

    public DaemonConnection(Uri endpoint, string token)
    {
        _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        _token = token ?? throw new ArgumentNullException(nameof(token));
    }

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        _mcpClient = new McpClient(_endpoint, _token);
        await _mcpClient.ConnectAsync(_endpoint, cancellationToken);
    }

    /// <summary>
    /// Call a tool on the daemon and return the result.
    /// </summary>
    public async Task<ToolResult> CallToolAsync(
        string toolName,
        Dictionary<string, object?>? arguments = null,
        CancellationToken cancellationToken = default
    )
    {
        if (_mcpClient == null)
        {
            throw new InvalidOperationException("Not connected to daemon");
        }

        var call = new ToolCall(toolName, arguments ?? new Dictionary<string, object?>());
        return await _mcpClient.CallToolAsync(call, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_mcpClient != null)
        {
            await _mcpClient.DisposeAsync();
            _mcpClient = null;
        }
    }
}
