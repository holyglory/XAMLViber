using XAMLViber.Abstractions;
using XAMLViber.Protocol.Tools;
using XAMLViber.Runtime.Internal;
using XAMLViber.Transport;

#pragma warning disable CA1510 // Use 'ArgumentNullException.ThrowIfNull' instead -- available only in net5.0+

namespace XAMLViber.Runtime;

/// <summary>
/// The concrete IMcpServer used in-process. Wraps a transport server, dispatches tool calls,
/// and publishes runtime events to subscribed clients.
/// </summary>
public sealed class McpServerHost : IMcpServer
{
    private readonly ToolRegistry _toolRegistry;
    private readonly ITransportServer _transportServer;
    private CancellationTokenSource? _cts;
    private Task? _acceptTask;

    public McpServerHost(ToolRegistry toolRegistry, ITransportServer transportServer, object? logger = null)
    {
#if !NETSTANDARD2_0
        ArgumentNullException.ThrowIfNull(toolRegistry);
        ArgumentNullException.ThrowIfNull(transportServer);
#else
        if (toolRegistry == null) throw new ArgumentNullException(nameof(toolRegistry));
        if (transportServer == null) throw new ArgumentNullException(nameof(transportServer));
#endif
        _toolRegistry = toolRegistry;
        _transportServer = transportServer;
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        await _transportServer.StartAsync(cancellationToken).ConfigureAwait(false);

        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Fork the background accept task
        _acceptTask = RunAcceptLoopAsync(_cts.Token);
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        _cts?.Cancel();

        if (_acceptTask != null)
        {
            try
            {
                await _acceptTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Expected
            }
        }

        await _transportServer.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    public IReadOnlyList<ToolDefinition> GetTools()
    {
        return _toolRegistry.List();
    }

    public Task<ToolResult> CallToolAsync(ToolCall call, CancellationToken cancellationToken = default)
    {
        return _toolRegistry.DispatchAsync(call, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
        }

        await _transportServer.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Reads from the transport server and forks a connection handler for each accepted connection.
    /// </summary>
    private async Task RunAcceptLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var transport in _transportServer.AcceptAsync(cancellationToken))
            {
                // Fork a connection handler for this transport
                _ = RunConnectionAsync(transport, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on shutdown
        }
    }

    /// <summary>
    /// Runs the connection handler for a single client connection.
    /// </summary>
    private async Task RunConnectionAsync(ITransport transport, CancellationToken cancellationToken)
    {
        try
        {
            var handler = new ConnectionHandler(_toolRegistry, transport);
            await handler.RunAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Suppress connection errors silently
        }
    }
}
