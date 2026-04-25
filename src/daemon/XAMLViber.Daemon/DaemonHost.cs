using Microsoft.Extensions.Hosting;
using XAMLViber.Runtime;
using XAMLViber.Transport;

namespace XAMLViber.Daemon;

public sealed class DaemonHost : IHostedService, IAsyncDisposable
{
    private readonly DaemonOptions _options;
    private readonly SessionManager _sessions;
    private readonly ToolRegistry _toolRegistry;
    private readonly IServiceProvider _services;
    private WebSocketTransportServer? _transportServer;
    private Task? _acceptLoopTask;
    private CancellationTokenSource? _stopCts;
    private Uri? _boundEndpoint;

    public DaemonHost(DaemonOptions options, SessionManager sessions, ToolRegistry toolRegistry, IServiceProvider services)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        _toolRegistry = toolRegistry ?? throw new ArgumentNullException(nameof(toolRegistry));
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _stopCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Generate or load auth token
        var token = GenerateAuthToken();
        var authToken = new AuthToken(token);

        // Bind transport server (prefer WebSocket on loopback)
        var endpoint = _options.BindEndpoint ?? new Uri("ws://127.0.0.1:0");
        _transportServer = new WebSocketTransportServer(endpoint, authToken);
        await _transportServer.StartAsync(cancellationToken).ConfigureAwait(false);

        _boundEndpoint = _transportServer.Endpoint;

        Console.WriteLine($"Daemon bound to {_boundEndpoint}");
        Console.WriteLine($"Auth token: {token}");

        // Write token file
        if (!string.IsNullOrEmpty(_options.TokenFilePath))
        {
            TokenFile.Write(_options.TokenFilePath, _boundEndpoint, token);
            Console.WriteLine($"Token written to {_options.TokenFilePath}");
        }

        // Start accept loop in background
        _acceptLoopTask = AcceptLoopAsync(_transportServer, _stopCts.Token);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _stopCts?.Cancel();

        if (_acceptLoopTask != null)
        {
            try
            {
                await _acceptLoopTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException) { }
        }

        if (_transportServer != null)
        {
            await _transportServer.DisposeAsync().ConfigureAwait(false);
        }

        if (!string.IsNullOrEmpty(_options.TokenFilePath) && File.Exists(_options.TokenFilePath))
        {
            try
            {
                File.Delete(_options.TokenFilePath);
            }
            catch { }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync(CancellationToken.None).ConfigureAwait(false);
        _stopCts?.Dispose();
    }

    private async Task AcceptLoopAsync(WebSocketTransportServer server, CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var transport in server.AcceptAsync(cancellationToken).ConfigureAwait(false))
            {
                _ = HandleClientAsync(transport, cancellationToken);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Accept loop error: {ex.Message}");
        }
    }

    private async Task HandleClientAsync(ITransport transport, CancellationToken cancellationToken)
    {
        await using var connection = new ClientConnection(transport, _toolRegistry, _sessions);

        try
        {
            await connection.RunAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Client connection error: {ex.Message}");
        }
    }

    private static string GenerateAuthToken()
    {
        return Guid.NewGuid().ToString("N");
    }
}

